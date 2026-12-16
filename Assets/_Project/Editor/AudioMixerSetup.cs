// AI-assisted: Claude Code, 15.12.2026, builds the game's Audio Mixer AM_Main (Master > Music, SFX, Ambience, UI, Voice, each with an exposed volume) for the course's audio requirement (Merve 15.12 22:24). Reviewed by Merve Özal.
using System;
using System.Linq;
using System.Reflection;
using Ashes.Audio;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace Ashes.EditorTools
{
    /// <summary>
    /// Ashes > Audio > Build Main Mixer. Unity has no public API for making a mixer, so this calls the editor's own
    /// AudioMixerController (the class behind Create > Audio Mixer) by reflection. Safe to run again: groups and exposed
    /// parameters that are already there are kept.
    /// </summary>
    public static class AudioMixerSetup
    {
        public const string AssetPath = "Assets/_Project/Audio/Resources/" + AudioMixing.ResourcePath + ".mixer";
        private const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

        [MenuItem("Ashes/Audio/Build Main Mixer")]
        public static void Build()
        {
            Assembly editor = typeof(Editor).Assembly;
            Type controllerType = editor.GetType("UnityEditor.Audio.AudioMixerController");
            Type groupType = editor.GetType("UnityEditor.Audio.AudioMixerGroupController");
            Type pathType = editor.GetType("UnityEditor.Audio.AudioGroupParameterPath");
            if (controllerType == null || groupType == null || pathType == null) { Debug.LogError("[NAV] mixer: the editor's mixer classes were not found"); return; }

            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(AssetPath));
            object controller = AssetDatabase.LoadMainAssetAtPath(AssetPath);
            if (controller == null)
            {
                MethodInfo create = controllerType.GetMethod("CreateMixerControllerAtPath", Any);
                controller = create.Invoke(null, new object[] { AssetPath });
            }
            object master = controllerType.GetProperty("masterGroup", Any).GetValue(controller);
            AddExposed(controller, controllerType, pathType, groupType, master, AudioMixing.ParameterFor(null));

            foreach (string name in AudioMixing.GroupNames)
            {
                object group = Find(controller, controllerType, name);
                if (group == null)
                {
                    group = controllerType.GetMethod("CreateNewGroup", Any).Invoke(controller, new object[] { name, false });
                    controllerType.GetMethod("AddChildToParent", Any).Invoke(controller, new[] { group, master });
                }
                AddExposed(controller, controllerType, pathType, groupType, group, AudioMixing.ParameterFor(name));
            }

            EditorUtility.SetDirty((UnityEngine.Object)controller);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(AssetPath);
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(AssetPath);
            string groups = mixer == null ? "none" : string.Join(", ", mixer.FindMatchingGroups("Master").Select(g => g.name));
            float db = 1f;
            bool exposed = mixer != null && mixer.GetFloat(AudioMixing.ParameterFor("Music"), out db);
            Debug.Log("[NAV] mixer " + AssetPath + ": groups " + groups + "; Music volume exposed " + exposed + " (" + db + " dB)");
        }

        private static object Find(object controller, Type controllerType, string name)
        {
            var groups = (System.Collections.IEnumerable)controllerType.GetMethod("GetAllAudioGroupsSlow", Any).Invoke(controller, null);
            foreach (object g in groups) if (((UnityEngine.Object)g).name == name) return g;
            return null;
        }

        // Expose the group's volume under a fixed name (MusicVolume, SFXVolume, ...) so the Settings sliders can set it.
        private static void AddExposed(object controller, Type controllerType, Type pathType, Type groupType, object group, string name)
        {
            object guid = groupType.GetMethod("GetGUIDForVolume", Any).Invoke(group, null);
            PropertyInfo exposedProperty = controllerType.GetProperty("exposedParameters", Any);
            var exposed = (Array)exposedProperty.GetValue(controller);
            Type entryType = exposed.GetType().GetElementType();
            FieldInfo guidField = entryType.GetField("guid", Any);
            FieldInfo nameField = entryType.GetField("name", Any);
            foreach (object e in exposed) if (guidField.GetValue(e).Equals(guid)) { RenameExposed(controller, exposedProperty, guidField, nameField, guid, name); return; }

            object path = Activator.CreateInstance(pathType, Any, null, new[] { group, guid }, null);
            controllerType.GetMethod("AddExposedParameter", Any).Invoke(controller, new[] { path });
            RenameExposed(controller, exposedProperty, guidField, nameField, guid, name);
        }

        private static void RenameExposed(object controller, PropertyInfo exposedProperty, FieldInfo guidField, FieldInfo nameField, object guid, string name)
        {
            var exposed = (Array)exposedProperty.GetValue(controller);
            for (int i = 0; i < exposed.Length; i++)
            {
                object e = exposed.GetValue(i);
                if (!guidField.GetValue(e).Equals(guid)) continue;
                nameField.SetValue(e, name); // a struct: change the copy, then put it back
                exposed.SetValue(e, i);
            }
            exposedProperty.SetValue(controller, exposed);
        }
    }
}
