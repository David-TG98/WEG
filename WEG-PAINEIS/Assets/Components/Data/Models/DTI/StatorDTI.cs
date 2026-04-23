using System;

namespace Components.Data.Model
{
	[Serializable]
	public enum PhaseType
	{
		MONO_PHASED = 1,
		THREE_PHASED = 2
	}

	[Serializable]
	public class StatorDTI
	{
		public string statorName;
		public int slots;
		public int poles;
		public PhaseType phaseType;
	}
}