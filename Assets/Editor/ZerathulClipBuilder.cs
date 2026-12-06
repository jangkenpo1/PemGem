using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class ZerathulClipBuilder
{
    const string Sheet = "Assets/Sprites/Characters/Enemies/Zerathul/zerathul_spritesheet_12baris.png";
    const string Dir = "Assets/Animations/Zerathul";

    [MenuItem("Tools/Zerathul/Build Missing Clips")]
    static void Build()
    {
        var sprites = AssetDatabase.LoadAllAssetsAtPath(Sheet)
            .OfType<Sprite>()
            .OrderBy(s => int.Parse(s.name.Substring(s.name.LastIndexOf('_') + 1)))
            .ToArray();

        if (sprites.Length != 64)
        {
            Debug.LogError("Jumlah sprite harus 64, sekarang: " + sprites.Length + ". Slice ulang sheet dulu.");
            return;
        }

        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(Dir + "/Zerathul.controller");
        if (ctrl == null)
        {
            Debug.LogError("Zerathul.controller tidak ditemukan di " + Dir);
            return;
        }
        var sm = ctrl.layers[0].stateMachine;

        string[] dirs = { "Down", "Up", "Left", "Right" };
        var kinds = new[]
        {
            (name: "Idle",   frames: 4, fps: 6f,  loop: true),
            (name: "Walk",   frames: 6, fps: 12f, loop: true),
            (name: "Attack", frames: 6, fps: 12f, loop: false),
        };

        int index = 0;
        int created = 0;
        foreach (var d in dirs)
        {
            foreach (var k in kinds)
            {
                int start = index;
                index += k.frames;

                string clipName = k.name + "_" + d;
                string path = Dir + "/" + clipName + ".anim";
                if (AssetDatabase.LoadAssetAtPath<AnimationClip>(path) != null) continue;

                var clip = new AnimationClip { frameRate = k.fps };
                var keys = new ObjectReferenceKeyframe[k.frames];
                for (int j = 0; j < k.frames; j++)
                {
                    keys[j] = new ObjectReferenceKeyframe
                    {
                        time = j / k.fps,
                        value = sprites[start + j]
                    };
                }

                var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
                AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

                var settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = k.loop;
                AnimationUtility.SetAnimationClipSettings(clip, settings);

                AssetDatabase.CreateAsset(clip, path);
                var state = sm.AddState(clipName);
                state.motion = clip;
                created++;
            }
        }

        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Zerathul: " + created + " clip baru dibuat.");
    }
}
