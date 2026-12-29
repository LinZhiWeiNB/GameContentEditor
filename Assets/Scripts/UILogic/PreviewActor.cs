using System.Collections.Generic;
using GameContentEditor;
using RebornFrame.Spell;
using UnityEngine;

namespace UILogic
{
    /// <summary>
    /// 预览场上的一个单位。预览单位可以选中，位置由 Locked 锁住。
    /// </summary>
    public class PreviewActor : MonoBehaviour
    {
        public bool Locked;

        [System.NonSerialized] public ulong StableId;
        [System.NonSerialized] public ulong PresetId;
        [System.NonSerialized] public EditorUnit Unit;
        [System.NonSerialized] public bool HasSample;
        [System.NonSerialized] public Vector3 HomePosition;
        [System.NonSerialized] public readonly List<ulong> DefaultTags = new List<ulong>();
        [System.NonSerialized] public readonly List<ulong> CastTags = new List<ulong>();
        [System.NonSerialized] public readonly List<ulong> Tags = new List<ulong>();
        [System.NonSerialized] public readonly List<SpellBuffSample> Buffs = new List<SpellBuffSample>();
        [System.NonSerialized] public readonly List<EditorUnitValue> InitialValues = new List<EditorUnitValue>();
        [System.NonSerialized] public readonly List<ulong> HiddenAttributes = new List<ulong>();
        [System.NonSerialized] public readonly List<ulong> TrackedAttributes = new List<ulong>();
        [System.NonSerialized] public readonly List<EditorUnitValue> Sampled = new List<EditorUnitValue>();
        [System.NonSerialized] public readonly List<EditorUnitValue> Previous = new List<EditorUnitValue>();
        [System.NonSerialized] public readonly List<string> Slots = new List<string>();

        int _fit;
        bool _chosen;
        bool _frameMarks;
        int _pick;

        public void RememberHome()
        {
            HomePosition = transform.position;
        }

        public float BodyRadius()
        {
            var box = GetComponent<BoxCollider>();
            if (box == null)
                return 1f;
            var half = box.size * 0.5f;
            var reach = Mathf.Max(
                Mathf.Abs(box.center.x) + Mathf.Abs(half.x),
                Mathf.Abs(box.center.y) + Mathf.Abs(half.y),
                Mathf.Abs(box.center.z) + Mathf.Abs(half.z));
            return reach > 0f ? reach : 1f;
        }

        public bool Tracks(ulong id)
        {
            if (UnitCatalogs.IsResource(id))
            {
                for (var i = 0; i < HiddenAttributes.Count; i++)
                {
                    if (HiddenAttributes[i] == id)
                        return false;
                }

                return true;
            }

            for (var i = 0; i < TrackedAttributes.Count; i++)
            {
                if (TrackedAttributes[i] == id)
                    return true;
            }

            return false;
        }

        public void RememberTags()
        {
            DefaultTags.Clear();
            DefaultTags.AddRange(Tags);
        }

        public void BindOutline(Material material)
        {
            var highlight = GetComponent<PreviewDummy>();
            if (highlight == null)
                highlight = gameObject.AddComponent<PreviewDummy>();
            highlight.BindOutline(material);
        }

        public void SetSelected(bool on)
        {
            _chosen = on;
        }

        public void ShowFrameMarks(bool on)
        {
            _frameMarks = on;
        }

        public void SetPick(int pick)
        {
            _pick = pick;
        }

        public void CollectOutline()
        {
            var color = PreviewOutline.Yellow;
            var show = _chosen;
            if (!show && _frameMarks && _pick == 1)
            {
                color = PreviewOutline.Green;
                show = true;
            }
            else if (!show && _frameMarks && _pick == 2)
            {
                color = PreviewOutline.Red;
                show = true;
            }

            if (!show)
                return;

            var renderers = GetComponentsInChildren<Renderer>(true);
            for (var i = 0; i < renderers.Length; i++)
            {
                var renderer = renderers[i];
                if (!IsOutlineBody(renderer))
                    continue;
                PreviewOutline.Add(renderer, color);
            }
        }

        bool IsOutlineBody(Renderer renderer)
        {
            if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy)
                return false;
            if (renderer is not MeshRenderer && renderer is not SkinnedMeshRenderer)
                return false;
            if (renderer.gameObject.name == "Outline")
                return false;
            if (renderer.GetComponent<TextMesh>() != null)
                return false;
            var dummy = renderer.GetComponentInParent<PreviewDummy>();
            if (dummy != null && dummy.IsPlate(renderer))
                return false;
            var filter = renderer.GetComponent<MeshFilter>();
            if (renderer is MeshRenderer && (filter == null || filter.sharedMesh == null))
                return false;
            if (renderer is SkinnedMeshRenderer skinned && skinned.sharedMesh == null)
                return false;
            return true;
        }

        public void ScheduleFit()
        {
            _fit = 2;
            FitCollider();
        }

        void LateUpdate()
        {
            if (_fit <= 0)
                return;
            _fit--;
            FitCollider();
        }

        public void FitCollider()
        {
            var renderers = GetComponentsInChildren<Renderer>(true);
            var has = false;
            var bounds = new Bounds(transform.position, Vector3.zero);
            for (var i = 0; i < renderers.Length; i++)
            {
                var renderer = renderers[i];
                if (renderer == null || renderer.gameObject.name == "Outline")
                    continue;
                if (renderer.GetComponent<TextMesh>() != null)
                    continue;
                if (!has)
                {
                    bounds = renderer.bounds;
                    has = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }

            var box = GetComponent<BoxCollider>();
            if (box == null)
                box = gameObject.AddComponent<BoxCollider>();
            if (!has)
            {
                box.center = new Vector3(0f, 1f, 0f);
                box.size = new Vector3(0.6f, 2f, 0.6f);
                return;
            }

            box.center = transform.InverseTransformPoint(bounds.center);
            var size = bounds.size;
            var scale = transform.lossyScale;
            box.size = new Vector3(
                size.x / Mathf.Max(0.0001f, Mathf.Abs(scale.x)),
                size.y / Mathf.Max(0.0001f, Mathf.Abs(scale.y)),
                size.z / Mathf.Max(0.0001f, Mathf.Abs(scale.z)));
        }
    }
}
