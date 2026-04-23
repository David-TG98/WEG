using System;

namespace Components.Data.Model
{
    [Serializable]
    public class LoginDTI
    {
        public string employeeId;
		public bool isClientAuthorized;
        public bool isAlreadyRunning;
	}
}