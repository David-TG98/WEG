using UnityEngine;
using System;

// Custom attribute that can be applied to fields to create a foldout group
[AttributeUsage(AttributeTargets.Field, AllowMultiple = false)]
public class FoldoutGroupAttribute : PropertyAttribute
{
    public string GroupName { get; private set; }
    public bool StartExpanded { get; private set; }

    public FoldoutGroupAttribute(string groupName, bool startExpanded = true)
    {
        GroupName = groupName;
        StartExpanded = startExpanded;
    }
}