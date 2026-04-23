using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "SO_Activity", menuName = "ScriptableObjects/SO_Activity")]
public class SO_Activity : ScriptableObject
{
    public int id;
    public Sprite projectIcon;
    public Sprite[] blueprints;
    public List<CableConnectionCodes> cableConnections;
    public TextAsset connectionsCSV;

    [ContextMenu("Read CSV File")]
    private void GetConnections()
    {
        cableConnections = new List<CableConnectionCodes>();

        var connections = CsvReader.ReadCsvFile(connectionsCSV);
        foreach (var item in connections)
        {
            cableConnections.Add(new CableConnectionCodes()
            {
                inCode = item.Item1,
                outCode = item.Item2,
            });
        }
    }
}