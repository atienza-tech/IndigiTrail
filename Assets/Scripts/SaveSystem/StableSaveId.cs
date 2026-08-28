using System.Text;
using UnityEngine;

/// <summary>
/// Creates deterministic identifiers without requiring scene references to be
/// reassigned. Object names and hierarchy positions should remain stable after
/// release. A serialized ID can be introduced later without changing the
/// central save format.
/// </summary>
public static class StableSaveId
{
    public static string ForComponent(Component component, string category)
    {
        if (component == null)
            return category + ":missing";

        var hierarchy = new StringBuilder(128);
        Transform current = component.transform;

        while (current != null)
        {
            hierarchy.Insert(
                0,
                current.GetSiblingIndex() + ":" + current.name + "/");

            current = current.parent;
        }

        return category + ":" + component.GetType().Name + ":" + hierarchy;
    }
}
