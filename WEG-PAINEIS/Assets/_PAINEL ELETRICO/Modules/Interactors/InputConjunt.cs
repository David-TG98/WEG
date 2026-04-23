[System.Serializable]
public struct InputConjunt
{
    public OVRInput.Button button;
    public OVRInput.Controller controller;

    public readonly bool GetValue() => OVRInput.GetDown(button, controller);
    public readonly bool Get() => OVRInput.Get(button, controller);
}

public static class InputConjuntExtension
{
    public static bool GetDown(this InputConjunt[] inputConjunt)
    {
        foreach (var ic in inputConjunt)
        {
            if (!ic.GetValue())
                continue;

            return true;
        }

        return false;
    }

    public static bool Get(this InputConjunt[] inputConjunt)
    {
        foreach (var ic in inputConjunt)
        {
            if (!ic.Get())
                continue;

            return true;
        }

        return false;
    }
}