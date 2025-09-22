using System;

namespace ZSO
{
	public enum DriveToIsoExceptions
	{
		Other,
		IsoFileAlreadyExists,
		DriveNotCdRom,
		DriveEmptyOrNotReady,
		NoFreeSpace
	}
}
