using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CharacterPipeline
{
    // Puts the player model into the battle's CharacterA in the open scene, keeping the CharacterA
    // object itself (BattleReplayController, StrokeAnimationPlayer and BattleCameraRig point at its
    // CharacterMotionPlayer / Transform, and its WorldHpBar child): the Mixamo instance is unpacked,
    // the hero's skeleton and skinned mesh become CharacterA's children (the hero avatar was built
    // with them directly under the Animator, so the paths match), the Animator takes the hero
    // avatar and override controller, the sword moves to the hero's SwordSocket by the same rule
    // CharacterModelSwitcher uses, the HP bar is raised by the height difference, and the Mixamo
    // meshes and skeleton are removed.
    public static class HeroSceneHookup
    {
        public const string HeroPrefab = "Assets/CharacterArt/Generated/Hero/Hero_Player.prefab";
        const float SwordForwardOffset = 0.4f; // CharacterModelSwitcher.SwordForwardOffset

        public static string Apply(float hpBarRaise)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return "Not in Play mode, please.";
            var report = new StringBuilder("CharacterA hookup:\n");
            GameObject a = GameObject.Find("CharacterA");
            if (a == null)
                return "CharacterA not found.";
            if (a.transform.Find("Armature") != null)
                return "CharacterA already has the hero skeleton.";

            if (PrefabUtility.IsPartOfPrefabInstance(a))
            {
                PrefabUtility.UnpackPrefabInstance(PrefabUtility.GetOutermostPrefabInstanceRoot(a), PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                report.Append(" unpacked the Character_TPose instance\n");
            }

            Transform sword = a.GetComponentsInChildren<Transform>(true).First(t => t.name == "TempSword");
            Transform hpBar = a.transform.Find("WorldHpBar");
            Vector3 swordWorldScale = sword.lossyScale;

            var heroAsset = AssetDatabase.LoadAssetAtPath<GameObject>(HeroPrefab);
            var hero = (GameObject)Object.Instantiate(heroAsset);
            hero.transform.SetParent(a.transform, false);
            hero.transform.localPosition = Vector3.zero;
            hero.transform.localRotation = Quaternion.identity;
            var heroAnimator = hero.GetComponent<Animator>();
            foreach (Transform child in hero.transform.Cast<Transform>().ToList())
                child.SetParent(a.transform, false);
            var animator = a.GetComponent<Animator>();
            animator.avatar = heroAnimator.avatar;
            animator.runtimeAnimatorController = heroAnimator.runtimeAnimatorController;
            Object.DestroyImmediate(hero);
            report.Append($" skeleton and Body moved under CharacterA; avatar {animator.avatar.name}, controller {animator.runtimeAnimatorController.name}\n");

            animator.Rebind();
            Transform hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            Transform socket = hand.Find(BattlePrefab.SocketName);
            sword.SetParent(socket, true);
            sword.SetPositionAndRotation(socket.position + socket.forward * SwordForwardOffset, socket.rotation);
            Vector3 ps = socket.lossyScale;
            sword.localScale = new Vector3(swordWorldScale.x / ps.x, swordWorldScale.y / ps.x, swordWorldScale.z / ps.x);
            report.Append($" TempSword (with SwordTip) under {hand.name}/{socket.name}, blade centre {SwordForwardOffset} m along the socket\n");

            foreach (string name in new[] { "Alpha_Joints", "Alpha_Surface", "mixamorig:Hips" })
            {
                Transform t = a.transform.Find(name);
                if (t != null)
                {
                    Object.DestroyImmediate(t.gameObject);
                    report.Append($" removed {name}\n");
                }
            }

            if (hpBar != null && hpBarRaise != 0f)
            {
                hpBar.localPosition += Vector3.up * hpBarRaise;
                report.Append($" WorldHpBar raised {hpBarRaise:F2} m to {hpBar.localPosition.y:F2}\n");
            }

            EditorSceneManager.MarkSceneDirty(a.scene);
            EditorSceneManager.SaveScene(a.scene);
            report.Append($" saved {a.scene.path}\n");
            return report.ToString();
        }
    }
}
