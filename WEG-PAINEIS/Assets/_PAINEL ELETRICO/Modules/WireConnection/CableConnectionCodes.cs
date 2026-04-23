using System;

public enum TypeOfPartConnection
{
	Button,
	Air,
	Rail,
	Motor,
	Command,
	Handle,
}

[Serializable]
public class CableConnectionCodes
{
	public string inCode;
	public string outCode;
}