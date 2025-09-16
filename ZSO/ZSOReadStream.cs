using K4os.Compression.LZ4;
using System;
using System.IO;

namespace ZSO
{
    public class ZSOReadStream : Stream
    {
        private readonly FileStream _isoStream;
        private readonly FileStream _isoStreamReal;
        private readonly uint[] _indexesBuff;
        private readonly long _totalBlock;
        private readonly bool _isDebug;

        private readonly uint _blockSize;
        private readonly byte _align;
        private readonly ulong _totalBytes;

        public ZSOReadStream(string filePath, string? debugIsoPath = null)
        {
            _isDebug = debugIsoPath != null;
            if (_isDebug)
                _isoStreamReal = new FileStream(debugIsoPath, FileMode.Open, FileAccess.Read, FileShare.Read);

            _isoStream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);

            // читаем заголовок
            if (ReadUInt32() != 1330858330U) // "ZISO"
                throw new Exception("Bad ZSO magic");

            uint headerSize = ReadUInt32();
            _totalBytes = ReadUInt64();
            _blockSize = ReadUInt32();
            byte ver = ReadByte();
            _align = ReadByte();
            _isoStream.ReadExactly(new byte[2], 0, 2); // reserved

            _totalBlock = (long)(_totalBytes / _blockSize);

            // читаем индексы
            _indexesBuff = new uint[_totalBlock + 1];
            var buf = new byte[4];
            for (int i = 0; i < _indexesBuff.Length; i++)
            {
                _isoStream.ReadExactly(buf, 0, 4);
                _indexesBuff[i] = BitConverter.ToUInt32(buf, 0);
            }

            Position = 0;
        }

        private uint ReadUInt32()
        {
            Span<byte> buf = stackalloc byte[4];
            _isoStream.ReadExactly(buf);
            return BitConverter.ToUInt32(buf);
        }

        private ulong ReadUInt64()
        {
            Span<byte> buf = stackalloc byte[8];
            _isoStream.ReadExactly(buf);
            return BitConverter.ToUInt64(buf);
        }

        private new byte ReadByte()
        {
            int b = _isoStream.ReadByte();
            if (b < 0) throw new EndOfStreamException();
            return (byte)b;
        }

        public override bool CanRead => true;
        public override bool CanSeek => true;
        public override bool CanWrite => false;
        public override long Length => (long)_totalBytes;
        public override long Position { get; set; }

        public override void Flush() => _isoStream.Flush();

        public override long Seek(long offset, SeekOrigin origin)
        {
            Position = origin switch
            {
                SeekOrigin.Begin => offset,
                SeekOrigin.Current => Position + offset,
                _ => throw new NotSupportedException()
            };
            return Position;
        }

        public override void SetLength(long value) => throw new NotSupportedException();

        public override int Read(byte[] reqBuffer, int reqOffset, int reqCount)
        {
            long blockIndex = Position / _blockSize;
            long offsetInBlock = Position % _blockSize;
            int remaining = reqCount, written = 0;

            while (remaining > 0 && blockIndex < _totalBlock)
            {
                uint index = _indexesBuff[blockIndex];
                bool isUncompressed = (index & 0x80000000) != 0;
                index &= 0x7FFFFFFF;

                ulong dataOffset = (ulong)index << _align;
                uint compressedSize = GetCompressedSize(blockIndex, dataOffset);

                var inBuf = new byte[compressedSize];
                _isoStream.Seek((long)dataOffset, SeekOrigin.Begin);
                _isoStream.ReadExactly(inBuf, 0, (int)compressedSize);

                byte[] outBuf = new byte[_blockSize];
                int outSize;

                if (isUncompressed)
                {
                    outSize = (int)_blockSize;
                    Buffer.BlockCopy(inBuf, 0, outBuf, 0, outSize);
                }
                else
                {
                    outSize = LZ4Codec.Decode(inBuf, 0, (int)compressedSize, outBuf, 0, outBuf.Length);
                    if (outSize <= 0) throw new Exception("Decompression failed");
                }

                int toCopy = (int)Math.Min(outSize - offsetInBlock, remaining);
                Array.Copy(outBuf, offsetInBlock, reqBuffer, reqOffset + written, toCopy);

                written += toCopy;
                remaining -= toCopy;
                blockIndex++;
                offsetInBlock = 0;
            }

            if (_isDebug)
                ValidateDebug(reqBuffer, reqOffset, written);

            Position += written;
            return written;
        }

        private uint GetCompressedSize(long blockIndex, ulong dataOffset)
        {
            uint nextIndex = _indexesBuff[blockIndex + 1] & 0x7FFFFFFF;
            ulong nextOffset = (ulong)nextIndex << _align;
            return (blockIndex == _totalBlock - 1)
                ? (uint)(_isoStream.Length - (long)dataOffset)
                : (uint)(nextOffset - dataOffset);
        }

        private void ValidateDebug(byte[] buffer, int offset, int count)
        {
            var check = new byte[count];
            _isoStreamReal.Seek(Position, SeekOrigin.Begin);
            _isoStreamReal.ReadExactly(check, 0, count);

            for (int i = 0; i < count; i++)
            {
                if (check[i] != buffer[offset + i])
                    throw new Exception($"ISO differed from ZSO at position {Position}");
            }
        }

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _isoStream?.Dispose();
                _isoStreamReal?.Dispose();
            }
            base.Dispose(disposing);
        }
    }

}
