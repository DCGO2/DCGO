using UnityEngine;
using UnityEditor;
using UnityEditorInternal;
using System;
using System.IO;

public static class JoystickInputUtility
{
    const string InputManagerPath = "ProjectSettings/InputManager.asset";
    const string BackupPath = "ProjectSettings/InputManager.asset.dcgo_backup";

    [MenuItem("Window/DCGO/Joystick Inputs/Disable Joystick Inputs")]
    static void DisableJoystickInputs()
    {
        if (!File.Exists(BackupPath))
        {
            File.Copy(InputManagerPath, BackupPath);
            Debug.Log("Input Manager backup created.");
        }

        UnityEngine.Object asset =
            AssetDatabase.LoadAllAssetsAtPath(InputManagerPath)[0];

        SerializedObject inputManager = new SerializedObject(asset);
        SerializedProperty axes = inputManager.FindProperty("m_Axes");

        int changed = 0;

        for (int i = 0; i < axes.arraySize; i++)
        {
            SerializedProperty axis = axes.GetArrayElementAtIndex(i);

            SerializedProperty type = axis.FindPropertyRelative("type");
            SerializedProperty positive =
                axis.FindPropertyRelative("positiveButton");
            SerializedProperty negative =
                axis.FindPropertyRelative("negativeButton");
            SerializedProperty altPositive =
                axis.FindPropertyRelative("altPositiveButton");
            SerializedProperty altNegative =
                axis.FindPropertyRelative("altNegativeButton");

            bool isJoystickAxis = type.intValue == 2;

            bool hasJoystickBinding =
                IsJoystickButton(positive.stringValue) ||
                IsJoystickButton(negative.stringValue) ||
                IsJoystickButton(altPositive.stringValue) ||
                IsJoystickButton(altNegative.stringValue);

            if (!isJoystickAxis && !hasJoystickBinding)
                continue;

            if (isJoystickAxis)
            {
                type.intValue = 0;
                positive.stringValue = "";
                negative.stringValue = "";
                altPositive.stringValue = "";
                altNegative.stringValue = "";
            }
            else
            {
                ClearJoystickButton(positive);
                ClearJoystickButton(negative);
                ClearJoystickButton(altPositive);
                ClearJoystickButton(altNegative);
            }

            changed++;

            Debug.Log("Disabled joystick input: " +
                axis.FindPropertyRelative("m_Name").stringValue);
        }

        inputManager.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();

        Debug.Log("Joystick input disabled. Entries changed: " + changed);
    }

    [MenuItem("Window/DCGO/Joystick Inputs/Restore Original Inputs")]
    static void RestoreJoystickInputs()
    {
        if (!File.Exists(BackupPath))
        {
            Debug.LogError("No Input Manager backup was found.");
            return;
        }

        if (!EditorUtility.DisplayDialog(
            "Restore Input Manager",
            "This will replace the current Input Manager with the original backup. Continue?",
            "Restore",
            "Cancel"))
        {
            return;
        }

        File.Copy(BackupPath, InputManagerPath, true);
        AssetDatabase.Refresh();

        Debug.Log("Original Input Manager configuration restored.");
    }

    static bool IsJoystickButton(string value)
    {
        return !string.IsNullOrEmpty(value) &&
               value.IndexOf("joystick", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    static void ClearJoystickButton(SerializedProperty property)
    {
        if (IsJoystickButton(property.stringValue))
            property.stringValue = "";
    }
}