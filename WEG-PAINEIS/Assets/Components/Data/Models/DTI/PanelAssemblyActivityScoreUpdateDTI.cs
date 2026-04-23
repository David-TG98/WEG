using System;
using System.Collections.Generic;
using UnityEngine;

namespace Components.Data.Model
{
    [Serializable]
    public class PanelAssemblyActivityScoreUpdateDTI
    {
        public string activityId;
        public float timeSpent;
        public string gradeSymbol;
        public int correctPartQuantity;
        public int correctConnectionQuantity;
		public int incorrectPartQuantity;
		public int incorrectConnectionQuantity;
		public List<string> incorrectParts;
        public List<string> incorrectConnections;
	}
}
