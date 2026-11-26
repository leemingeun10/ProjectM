using System;
using System.Collections;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace Game.Editor
{
    // Builds Assets/Audio/Resources/GameMixer.mixer: Master with four groups (Music, Ambience,
    // Effects, Ui), each group's volume exposed as "<Group>Volume". Unity has no public API for
    // making a mixer, so this goes through the editor's own (internal) AudioMixerController the
    // way the Audio Mixer window does. Safe to run again: it only adds what is missing.
    public static class AudioMixerBuilder
    {
        public const string MixerPath = "Assets/Audio/Resources/GameMixer.mixer";
        public static readonly string[] Groups = { "Music", "Ambience", "Effects", "Ui" };

        [MenuItem("Tools/Sound/Build Game Mixer")]
        public static void BuildMenu() => Debug.Log(Build());

        public static string Build()
        {
            System.IO.Directory.CreateDirectory("Assets/Audio/Resources");

            Assembly editor = typeof(UnityEditor.Editor).Assembly;
            Type controllerType = editor.GetType("UnityEditor.Audio.AudioMixerController", true);
            Type groupType = editor.GetType("UnityEditor.Audio.AudioMixerGroupController", true);
            Type pathType = editor.GetType("UnityEditor.Audio.AudioGroupParameterPath", true);
            Type exposedType = editor.GetType("UnityEditor.Audio.ExposedAudioParameter", true);
            const BindingFlags any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

            object controller = AssetDatabase.LoadAssetAtPath(MixerPath, controllerType);
            if (controller == null)
                controller = controllerType.GetMethod("CreateMixerControllerAtPath", any).Invoke(null, new object[] { MixerPath });
            object master = controllerType.GetProperty("masterGroup", any).GetValue(controller);
            MethodInfo createGroup = controllerType.GetMethod("CreateNewGroup", any);
            MethodInfo addChild = controllerType.GetMethod("AddChildToParent", any);
            MethodInfo addExposed = controllerType.GetMethod("AddExposedParameter", any);
            MethodInfo volumeGuid = groupType.GetMethod("GetGUIDForVolume", any);
            PropertyInfo exposedProp = controllerType.GetProperty("exposedParameters", any);

            PropertyInfo children = groupType.GetProperty("children", any);
            foreach (string name in Groups)
            {
                object group = null;
                foreach (object child in (IEnumerable)children.GetValue(master))
                {
                    if (((UnityEngine.Object)child).name == name)
                        group = child;
                }
                if (group == null)
                {
                    group = createGroup.Invoke(controller, new object[] { name, false });
                    addChild.Invoke(controller, new[] { group, master });
                }
                object guid = volumeGuid.Invoke(group, null);
                bool already = false;
                foreach (object p in (Array)exposedProp.GetValue(controller))
                    already |= exposedType.GetField("guid", any).GetValue(p).Equals(guid);
                if (already)
                    continue;
                object path = Activator.CreateInstance(pathType, group, guid);
                addExposed.Invoke(controller, new[] { path });

                // The new parameter is named "MyExposedParam..."; give it the group's name.
                var list = (Array)exposedProp.GetValue(controller);
                for (int i = 0; i < list.Length; i++)
                {
                    object p = list.GetValue(i);
                    FieldInfo guidField = exposedType.GetField("guid", any);
                    FieldInfo nameField = exposedType.GetField("name", any);
                    if (guidField.GetValue(p).Equals(guid))
                    {
                        nameField.SetValue(p, name + "Volume");
                        list.SetValue(p, i);
                    }
                }
                exposedProp.SetValue(controller, list);
            }

            EditorUtility.SetDirty((UnityEngine.Object)controller);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(MixerPath);
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            var report = new System.Text.StringBuilder($"built {MixerPath}:");
            foreach (string name in Groups)
            {
                AudioMixerGroup[] found = mixer.FindMatchingGroups("Master/" + name);
                bool exposed = mixer.GetFloat(name + "Volume", out float db);
                report.Append($" {name} group={found.Length} exposed={exposed} ({db} dB);");
            }
            return report.ToString();
        }
    }
}
