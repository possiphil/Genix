using System;
using System.Linq;
using Genix.Editor.Utilities;
using UnityEditor;
using UnityEngine;

namespace Genix.Editor.Inspectors
{
    public sealed partial class AssetPoolEditor
    {

        private void ShowStaticAssetMessage(string message, MessageType messageType)
        {
            _staticAssetMessage = message;
            _staticAssetMessageType = messageType;
            _staticAssetMessageUntil = EditorApplication.timeSinceStartup + 3.0;

            Repaint();
        }

        private void DrawStaticAssetMessage()
        {
            if (string.IsNullOrWhiteSpace(_staticAssetMessage))
                return;

            if (EditorApplication.timeSinceStartup > _staticAssetMessageUntil)
                return;

            EditorGUILayout.Space(3f);
            EditorGUILayout.HelpBox(_staticAssetMessage, _staticAssetMessageType);
        }

        private bool HasMissingStaticAssets()
        {
            for (int i = 0; i < _staticAssets.arraySize; i++)
            {
                SerializedProperty assetProperty = _staticAssets.GetArrayElementAtIndex(i);

                if (!assetProperty.objectReferenceValue)
                    return true;
            }

            return false;
        }

    }
}
