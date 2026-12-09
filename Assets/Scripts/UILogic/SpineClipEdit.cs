using System;
using System.Collections.Generic;
using FairyGUI;
using UnityEngine;

namespace UILogic
{
    /// <summary>
    /// Spine 片段的下拉、时长和边缘拖动。技能编辑器和弹道编辑器共用。
    /// 选中动画后，片段时长是动画时长除以播放速度。
    /// </summary>
    public static class SpineClipEdit
    {
        public static float Speed(float speed)
        {
            return speed > 0.0001f ? speed : 1f;
        }

        public static float Seconds(List<SpellPreviewStage.SpineClipChoice> options, string id)
        {
            if (options == null || string.IsNullOrEmpty(id))
                return -1f;
            for (var i = 0; i < options.Count; i++)
            {
                if (options[i].Id == id)
                    return options[i].Seconds;
            }

            return -1f;
        }

        public static bool TryDuration(
            List<SpellPreviewStage.SpineClipChoice> options,
            string id,
            float speed,
            out float duration)
        {
            var seconds = Seconds(options, id);
            if (seconds < 0f)
            {
                duration = 0f;
                return false;
            }

            duration = Mathf.Max(0.01f, seconds / Speed(speed));
            return true;
        }

        public static float EarliestX(float originX, float animStart, float speed, float px)
        {
            var earliest = originX - TimelineBoard.ToPixels(animStart / Speed(speed), px);
            return earliest < 0f ? 0f : earliest;
        }

        public static float MaxWidth(float animSeconds, float animStart, float speed, float px)
        {
            if (animSeconds < 0f)
                return float.PositiveInfinity;
            return TimelineBoard.ToPixels(Mathf.Max(0.01f, (animSeconds - animStart) / Speed(speed)), px);
        }

        public static void ApplyResize(
            int edge,
            float buttonX,
            float buttonWidth,
            float px,
            float animStart,
            float originDuration,
            float animSeconds,
            float speed,
            out float startSeconds,
            out float duration,
            out float nextAnimStart)
        {
            var rateSpeed = Speed(speed);
            duration = Mathf.Max(TimelineBoard.ToSeconds(8f, px), TimelineBoard.ToSeconds(buttonWidth, px));
            nextAnimStart = animStart;
            if (edge == 1)
            {
                var endFrame = animStart + originDuration * rateSpeed;
                var startFrame = endFrame - duration * rateSpeed;
                if (startFrame < 0f)
                    startFrame = 0f;
                if (startFrame > endFrame)
                    startFrame = endFrame;
                nextAnimStart = startFrame;
                duration = Mathf.Max(TimelineBoard.ToSeconds(8f, px), (endFrame - startFrame) / rateSpeed);
            }
            else if (edge == 2 && animSeconds >= 0f)
            {
                var endFrame = nextAnimStart + duration * rateSpeed;
                if (endFrame > animSeconds)
                    duration = Mathf.Max(TimelineBoard.ToSeconds(8f, px), (animSeconds - nextAnimStart) / rateSpeed);
            }

            startSeconds = TimelineBoard.ToSeconds(buttonX, px);
        }

        public static void Fill(
            GComboBox box,
            List<SpellPreviewStage.SpineClipChoice> options,
            string current,
            string prompt,
            string emptyLabel,
            Func<bool> blocked,
            Action<string> pick)
        {
            if (box == null)
                return;
            if (options == null)
                options = new List<SpellPreviewStage.SpineClipChoice>();
            var known = false;
            for (var i = 0; i < options.Count; i++)
            {
                if (options[i].Id == current)
                {
                    known = true;
                    break;
                }
            }

            var extra = string.IsNullOrEmpty(current) || !known ? 1 : 0;
            var labels = new string[options.Count + extra];
            var values = new string[options.Count + extra];
            var index = 0;
            if (extra == 1)
            {
                labels[0] = string.IsNullOrEmpty(current)
                    ? (options.Count == 0 ? emptyLabel : prompt)
                    : current;
                values[0] = current ?? "";
                index = 1;
            }

            for (var i = 0; i < options.Count; i++)
            {
                labels[index] = options[i].Label;
                values[index] = options[i].Id;
                index++;
            }

            box.onChanged.Set(() => { });
            box.items = labels;
            box.values = values;
            box.value = current ?? "";
            box.onChanged.Set(() =>
            {
                if (blocked != null && blocked())
                    return;
                if (pick != null)
                    pick(box.value ?? "");
            });
        }
    }
}
