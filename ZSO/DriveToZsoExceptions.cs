using System;

namespace ZSO
{
	public enum DriveToZsoExceptions
	{
		Other,
		ZsoFileAlreadyExists,
		DriveNotCdRom,
		DriveEmptyOrNotReady,
		NoFreeSpace
	}
}
