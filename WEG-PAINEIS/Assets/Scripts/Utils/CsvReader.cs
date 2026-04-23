using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class CsvReader
{
    [Button("READ")]
    public static List<(string, string)> ReadCsvFile(TextAsset textAsset)
    {
        string path = string.Empty;

#if UNITY_EDITOR
        path = UnityEditor.AssetDatabase.GetAssetPath(textAsset);
#endif

        string[] lines = File.ReadAllLines(path);

        List<(string, string)> result = new List<(string, string)>();
        for (int i = 1; i < lines.Length; i++)
        {
            string[] values = lines[i].Split(',');
            result.Add((values[1], values[3]));
        }

        return result;
    }
}