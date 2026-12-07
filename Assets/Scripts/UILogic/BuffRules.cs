using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Google.Protobuf;
using Google.Protobuf.Collections;
using RebornFrame.Spell;
using GameContentEditor;

namespace UILogic
{
    static class BuffRules
    {
        const double FixedScale = 4294967296.0;

        public static bool Normalize(BuffDefinitionConfig buff)
        {
            if (buff == null)
            {
                return false;
            }

            var changed = RepairFixedValues(buff);
            switch ((BuffDurationPolicy)buff.DurationPolicy)
            {
                case BuffDurationPolicy.Instant:
                    changed |= ForceInstant(buff);
                    break;
                case BuffDurationPolicy.Duration:
                    changed |= EnsureDuration(buff);
                    break;
                default:
                    changed |= ClampStacks(buff, 1);
                    break;
            }

            return changed;
        }

        public static bool ForceInstant(BuffDefinitionConfig buff)
        {
            var changed = false;
            if (buff.MaxStacks != 0)
            {
                buff.MaxStacks = 0;
                changed = true;
            }

            if (buff.DurationSteps != 0)
            {
                buff.DurationSteps = 0;
                changed = true;
            }

            if (buff.Identity == 0)
            {
                buff.Identity = (int)BuffStackIdentity.PerTarget;
                changed = true;
            }

            if (buff.Overflow == 0)
            {
                buff.Overflow = (int)BuffStackOverflow.Reject;
                changed = true;
            }

            if (buff.DurationMode == 0)
            {
                buff.DurationMode = (int)BuffDurationMode.Shared;
                changed = true;
            }

            if (buff.RefreshPolicy == 0)
            {
                buff.RefreshPolicy = (int)BuffRefreshPolicy.KeepRemain;
                changed = true;
            }

            if (buff.PeriodReset == 0)
            {
                buff.PeriodReset = (int)BuffPeriodResetPolicy.Keep;
                changed = true;
            }

            if (buff.GrantedTags.Count > 0)
            {
                buff.GrantedTags.Clear();
                changed = true;
            }

            if (buff.UpdateEffects.Count > 0)
            {
                buff.UpdateEffects.Clear();
                changed = true;
            }

            if (buff.RemoveEffects.Count > 0)
            {
                buff.RemoveEffects.Clear();
                changed = true;
            }

            if (buff.PeriodicTriggers.Count > 0)
            {
                buff.PeriodicTriggers.Clear();
                changed = true;
            }

            if (buff.EventTriggers.Count > 0)
            {
                buff.EventTriggers.Clear();
                changed = true;
            }

            for (var i = buff.CreateEffects.Count - 1; i >= 0; i--)
            {
                if (new BuffEffectId(buff.CreateEffects[i].EffectId) != LibraryBuff.GrantTagEffect)
                {
                    continue;
                }

                buff.CreateEffects.RemoveAt(i);
                changed = true;
            }

            return changed;
        }

        public static bool IsInstant(BuffDefinitionConfig buff)
        {
            return buff != null && (BuffDurationPolicy)buff.DurationPolicy == BuffDurationPolicy.Instant;
        }

        public static string FrameTitle(ulong id)
        {
            return ProjectSession.BuffName(id);
        }

        public static string FrameDetail(ulong id, int stacks, int remain)
        {
            var text = stacks + "层";
            var buff = Defined(id);
            if (buff == null)
                return text;
            switch ((BuffDurationPolicy)buff.DurationPolicy)
            {
                case BuffDurationPolicy.Infinite:
                    return text + " · 永久";
                case BuffDurationPolicy.Instant:
                    return text + " · 瞬时";
                case BuffDurationPolicy.Duration:
                    if ((BuffDurationMode)buff.DurationMode == BuffDurationMode.PerLayer)
                        return text + " · 按层";
                    return text + " · 剩余 " + remain;
                default:
                    return text;
            }
        }

        static BuffDefinitionConfig Defined(ulong id)
        {
            var buff = ProjectSession.FindBuff(ProjectSession.OwnModule, id);
            if (buff != null)
                return buff;
            for (var i = 0; i < ProjectSession.Sources.Count; i++)
            {
                buff = ProjectSession.FindBuff(ProjectSession.Sources[i].Module, id);
                if (buff != null)
                    return buff;
            }

            return null;
        }

        public static string Policy(int value)
        {
            switch ((BuffDurationPolicy)value)
            {
                case BuffDurationPolicy.Instant: return "瞬时";
                case BuffDurationPolicy.Duration: return "计时";
                case BuffDurationPolicy.Infinite: return "永久";
                default: return "未设置";
            }
        }

        public static string Identity(int value)
        {
            switch ((BuffStackIdentity)value)
            {
                case BuffStackIdentity.PerTarget: return "同目标";
                case BuffStackIdentity.PerTargetAndSource: return "同目标同来源";
                default: return "未设置";
            }
        }

        public static string Overflow(int value)
        {
            switch ((BuffStackOverflow)value)
            {
                case BuffStackOverflow.Reject: return "拒绝";
                case BuffStackOverflow.RefreshDuration: return "只刷新时长";
                default: return "未设置";
            }
        }

        public static string Mode(int value)
        {
            switch ((BuffDurationMode)value)
            {
                case BuffDurationMode.Shared: return "共用";
                case BuffDurationMode.PerLayer: return "按层";
                default: return "未设置";
            }
        }

        public static string Refresh(int value)
        {
            switch ((BuffRefreshPolicy)value)
            {
                case BuffRefreshPolicy.KeepRemain: return "保留剩余";
                case BuffRefreshPolicy.RefreshAll: return "全部重置";
                default: return "未设置";
            }
        }

        public static string Period(int value)
        {
            switch ((BuffPeriodResetPolicy)value)
            {
                case BuffPeriodResetPolicy.Keep: return "保留倒计时";
                case BuffPeriodResetPolicy.Reset: return "拨回间隔";
                default: return "未设置";
            }
        }

        public static string Match(int mode)
        {
            return mode == (int)TagMatch.Exact ? "精确"
                : mode == (int)TagMatch.Upward ? "向上"
                : mode == (int)TagMatch.Any ? "任意"
                : "向下";
        }

        public static string Duration(BuffDefinitionConfig buff)
        {
            if ((BuffDurationPolicy)buff.DurationPolicy != BuffDurationPolicy.Duration)
            {
                return "当前策略不使用";
            }

            return buff.DurationSteps + " 步 · " + Tag(buff.DurationClockTag) + " · " + Match(buff.DurationMatch);
        }

        public static string Exclusive(BuffDefinitionConfig buff)
        {
            if (buff.ExclusiveGroup == 0)
            {
                return "不互斥";
            }

            return Tag(buff.ExclusiveGroup) + " · 优先级 " + buff.ExclusivePriority;
        }

        public static string Requirement(BuffDefinitionConfig buff)
        {
            return Gate(
                BuffGate.Requirement((BuffGateMode)buff.RequirementMode, buff.RequirementCondition),
                buff.RequirementTags,
                buff.RequirementCondition,
                false);
        }

        public static string Immunity(BuffDefinitionConfig buff)
        {
            return Gate(
                BuffGate.Immunity((BuffGateMode)buff.ImmunityMode),
                buff.ImmunityTags,
                buff.ImmunityCondition,
                true);
        }

        static string Gate(BuffGateMode mode, RepeatedField<ulong> tags, string formula, bool immunity)
        {
            if (mode == BuffGateMode.Custom)
            {
                if (immunity)
                    return string.IsNullOrWhiteSpace(formula) ? "0" : formula;
                return FormulaField.Shown(formula);
            }

            return (mode == BuffGateMode.All ? "全部" : "任意") + " · " + JoinTags(tags);
        }

        public static string Effects(BuffDefinitionConfig buff)
        {
            return "创建 " + buff.CreateEffects.Count
                   + " · 更新 " + buff.UpdateEffects.Count
                   + " · 结束 " + buff.RemoveEffects.Count;
        }

        public static string Triggers(BuffDefinitionConfig buff)
        {
            return "周期 " + buff.PeriodicTriggers.Count + " · 事件 " + buff.EventTriggers.Count;
        }

        public static string Tag(ulong id)
        {
            if (id == 0)
            {
                return "无";
            }

            var tag = new TagId(id);
            return ProjectSession.TagName(id, tag.LocalId) + "  " + tag;
        }

        public static string Attribute(ulong id)
        {
            if (id == 0)
            {
                return "未选择";
            }

            var attribute = new AttributeId(id);
            return ProjectSession.AttributeName(id, attribute.LocalId) + "  " + attribute;
        }

        public static string JoinTags(RepeatedField<ulong> tags)
        {
            if (tags == null || tags.Count == 0)
            {
                return "无";
            }

            var text = new StringBuilder();
            for (var i = 0; i < tags.Count; i++)
            {
                if (i > 0)
                {
                    text.Append("、");
                }

                text.Append(Tag(tags[i]));
            }

            return text.ToString();
        }

        public static string PartyLabel(string formula, int party)
        {
            if (!string.IsNullOrWhiteSpace(formula))
            {
                var text = formula.Trim();
                if (text != "目标" && text != "来源" && text != "target" && text != "source")
                {
                    return text;
                }
            }

            return party == (int)BuffEffectParty.Source ? "此buff的来源" : "此buff的目标";
        }

        static string AimLabel(int party, string formula, bool sourceSide)
        {
            if (!string.IsNullOrWhiteSpace(formula))
            {
                var text = formula.Trim();
                if (text != "目标" && text != "来源" && text != "target" && text != "source")
                {
                    return text;
                }
            }

            if (sourceSide)
            {
                return party == 1 ? "此buff的目标" : "此buff的来源";
            }

            return party == 2 ? "此buff的来源" : "此buff的目标";
        }

        public static string EffectTitle(BuffEffectConfig effect)
        {
            if (effect == null)
            {
                return "";
            }

            var imported = BuffEffectLibrary.Find(effect.EffectId);
            if (imported != null)
            {
                return imported.Label;
            }

            return "自定义 " + new BuffEffectId(effect.EffectId);
        }

        public static string EffectMeta(BuffEffectConfig effect)
        {
            if (effect == null)
            {
                return "";
            }

            var id = new BuffEffectId(effect.EffectId);
            try
            {
                if (id == LibraryBuff.AddModifierEffect)
                {
                    var message = AddModifierBuffEffectConfig.Parser.ParseFrom(effect.Parameters);
                    return Attribute(message.Attribute) + " · " + Channel(message.Channel) + " · "
                        + (string.IsNullOrEmpty(message.Formula)
                            ? FormatBits(message.ValueBits, Fractional(message.Channel))
                            : message.Formula);
                }

                if (id == LibraryBuff.RequestCurrentValueEffect)
                {
                    var message = RequestCurrentValueBuffEffectConfig.Parser.ParseFrom(effect.Parameters);
                    return Attribute(message.Attribute) + " · "
                        + (string.IsNullOrEmpty(message.Formula)
                            ? FormatBits(message.DeltaBits, false)
                            : message.Formula);
                }

                if (id == LibraryBuff.GrantTagEffect)
                {
                    return Tag(GrantTagBuffEffectConfig.Parser.ParseFrom(effect.Parameters).Tag);
                }

                if (id == LibraryBuff.RemoveTagEffect)
                {
                    return Tag(RemoveTagBuffEffectConfig.Parser.ParseFrom(effect.Parameters).Tag);
                }

                if (id == LibraryBuff.ApplyBuffEffect)
                {
                    var message = ApplyBuffEffectConfig.Parser.ParseFrom(effect.Parameters);
                    var buff = message.BuffId == 0 ? "未选择" : ProjectSession.BuffName(message.BuffId);
                    var to = effect.TargetParty != 0 || !string.IsNullOrWhiteSpace(effect.Target)
                        ? AimLabel(effect.TargetParty, effect.Target, false)
                        : PartyLabel(message.Target, message.TargetParty);
                    var from = effect.SourceParty != 0 || !string.IsNullOrWhiteSpace(effect.Source)
                        ? AimLabel(effect.SourceParty, effect.Source, true)
                        : PartyLabel(message.Source, message.SourceParty);
                    return buff + " · " + to + " · " + from;
                }

                if (id == LibraryBuff.WriteEventFieldEffect)
                {
                    var message = WriteEventFieldBuffEffectConfig.Parser.ParseFrom(effect.Parameters);
                    if (message.Entries.Count == 0)
                    {
                        return "未填写";
                    }

                    var text = new StringBuilder();
                    for (var index = 0; index < message.Entries.Count; index++)
                    {
                        if (string.IsNullOrWhiteSpace(message.Entries[index].Formula))
                        {
                            continue;
                        }

                        if (text.Length > 0)
                        {
                            text.Append(" · ");
                        }

                        text.Append(message.Entries[index].Field);
                    }

                    return text.Length == 0 ? "未填写" : text.ToString();
                }
            }
            catch (Exception)
            {
                return "参数无法读取";
            }

            return "版本 " + effect.Version;
        }

        public static string Channel(int channel)
        {
            switch ((AttributeModifierChannel)channel)
            {
                case AttributeModifierChannel.BaseOverride: return "基础重载";
                case AttributeModifierChannel.BaseAdd: return "基础加值";
                case AttributeModifierChannel.BasePercent: return "基础百分比";
                case AttributeModifierChannel.ExtraOverride: return "额外重载";
                case AttributeModifierChannel.ExtraAdd: return "额外加值";
                case AttributeModifierChannel.ExtraPercent: return "额外百分比";
                case AttributeModifierChannel.FinalOverride: return "最终重载";
                default: return "通道 " + channel;
            }
        }

        public static string FormatBits(long bits, bool fractional)
        {
            if (!fractional)
            {
                return bits.ToString(CultureInfo.InvariantCulture);
            }

            return (bits / FixedScale).ToString("0.####", CultureInfo.InvariantCulture);
        }

        public static bool TryParseBits(string text, bool fractional, out long bits)
        {
            bits = 0;
            text = (text ?? "").Trim();
            if (text.Length == 0)
            {
                return false;
            }

            if (!fractional)
            {
                return long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out bits);
            }

            if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number)
                && !double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out number))
            {
                return false;
            }

            var raw = Math.Round(number * FixedScale);
            if (raw > long.MaxValue || raw < long.MinValue)
            {
                return false;
            }

            bits = (long)raw;
            return true;
        }

        public static bool Fractional(int channel)
        {
            return channel == (int)AttributeModifierChannel.BasePercent
                || channel == (int)AttributeModifierChannel.ExtraPercent;
        }

        public static string ValueHint(ulong attribute, int channel)
        {
            if (Fractional(channel))
            {
                return "小数。0.25 表示增加 25%。";
            }

            var kind = KindOf(attribute);
            if (kind == AttributeValueKind.Bool)
            {
                return "0 或 1。";
            }

            return "按属性的原始值填写。";
        }

        public static bool TryParsePair(string text, out ulong id)
        {
            id = 0;
            text = (text ?? "").Trim();
            var split = text.Split(':');
            if (split.Length != 2
                || !uint.TryParse(split[0], out var author)
                || !uint.TryParse(split[1], out var local))
            {
                return false;
            }

            id = ((ulong)author << 32) | local;
            return true;
        }

        public static BuffEffectConfig NewCurrentValue()
        {
            return new BuffEffectConfig
            {
                EffectId = LibraryBuff.RequestCurrentValueEffect.Value,
                Version = LibraryBuff.BuiltinPayloadVersion,
                Parameters = ByteString.CopyFrom(new RequestCurrentValueBuffEffectConfig().ToByteArray()),
            };
        }

        public static void CollectAttributes(List<AttributeDefinitionConfig> into)
        {
            into.Clear();
            var seen = new HashSet<ulong>();
            Add(ProjectSession.OwnModule);
            for (var i = 0; i < ProjectSession.Sources.Count; i++)
            {
                Add(ProjectSession.Sources[i].Module);
            }

            into.Sort((left, right) => left.Id.CompareTo(right.Id));

            void Add(SpellModuleData module)
            {
                if (module == null)
                {
                    return;
                }

                for (var i = 0; i < module.Attributes.Count; i++)
                {
                    var definition = module.Attributes[i];
                    if (definition != null && seen.Add(definition.Id))
                    {
                        into.Add(definition);
                    }
                }
            }
        }

        public static bool Shadows(ulong id)
        {
            for (var i = 0; i < ProjectSession.Sources.Count; i++)
            {
                if (ProjectSession.FindBuff(ProjectSession.Sources[i].Module, id) != null)
                {
                    return true;
                }
            }

            return false;
        }

        static bool EnsureDuration(BuffDefinitionConfig buff)
        {
            var changed = ClampStacks(buff, 1);
            if (buff.DurationSteps < 1)
            {
                buff.DurationSteps = 1;
                changed = true;
            }

            if (buff.DurationSteps > LibraryBuff.MaxDurationSteps)
            {
                buff.DurationSteps = LibraryBuff.MaxDurationSteps;
                changed = true;
            }

            if (buff.DurationMatch == 0)
            {
                buff.DurationMatch = (int)TagMatch.Downward;
                changed = true;
            }

            return changed;
        }

        static bool ClampStacks(BuffDefinitionConfig buff, int minimum)
        {
            var next = buff.MaxStacks;
            if (next < minimum)
            {
                next = minimum;
            }

            if (next > LibraryBuff.MaxStacks)
            {
                next = LibraryBuff.MaxStacks;
            }

            if (next == buff.MaxStacks)
            {
                return false;
            }

            buff.MaxStacks = next;
            return true;
        }

        public static bool RepairFixedValues(BuffDefinitionConfig buff)
        {
            return buff != null && UnscaleFixedValues(buff);
        }

        static bool UnscaleFixedValues(BuffDefinitionConfig buff)
        {
            var changed = Unscale(buff.CreateEffects);
            changed |= Unscale(buff.UpdateEffects);
            changed |= Unscale(buff.RemoveEffects);
            for (var i = 0; i < buff.PeriodicTriggers.Count; i++)
            {
                var trigger = buff.PeriodicTriggers[i];
                if (trigger != null)
                {
                    changed |= Unscale(trigger.Effects);
                }
            }

            for (var i = 0; i < buff.EventTriggers.Count; i++)
            {
                var trigger = buff.EventTriggers[i];
                if (trigger != null)
                {
                    changed |= Unscale(trigger.Effects);
                }
            }

            return changed;

            static bool Unscale(RepeatedField<BuffEffectConfig> effects)
            {
                if (effects == null)
                {
                    return false;
                }

                var changed = false;
                for (var i = 0; i < effects.Count; i++)
                {
                    changed |= UnscaleOne(effects[i]);
                }

                return changed;
            }
        }

        static bool UnscaleOne(BuffEffectConfig effect)
        {
            if (effect == null || effect.Parameters == null || effect.Parameters.IsEmpty)
            {
                return false;
            }

            var id = new BuffEffectId(effect.EffectId);
            try
            {
                if (id == LibraryBuff.AddModifierEffect)
                {
                    var message = AddModifierBuffEffectConfig.Parser.ParseFrom(effect.Parameters);
                    if (Fractional(message.Channel) || KindOf(message.Attribute) != AttributeValueKind.Fixed64)
                    {
                        return false;
                    }

                    if (!TryUnscale(message.ValueBits, out var bits))
                    {
                        return false;
                    }

                    message.ValueBits = bits;
                    effect.Parameters = ByteString.CopyFrom(message.ToByteArray());
                    return true;
                }

                if (id == LibraryBuff.RequestCurrentValueEffect)
                {
                    var message = RequestCurrentValueBuffEffectConfig.Parser.ParseFrom(effect.Parameters);
                    if (KindOf(message.Attribute) != AttributeValueKind.Fixed64)
                    {
                        return false;
                    }

                    if (!TryUnscale(message.DeltaBits, out var bits))
                    {
                        return false;
                    }

                    message.DeltaBits = bits;
                    effect.Parameters = ByteString.CopyFrom(message.ToByteArray());
                    return true;
                }
            }
            catch (InvalidProtocolBufferException)
            {
                return false;
            }

            return false;
        }

        static bool TryUnscale(long bits, out long human)
        {
            const long scale = 4294967296L;
            human = bits;
            if (bits == 0 || bits % scale != 0)
            {
                return false;
            }

            human = bits / scale;
            return true;
        }

        static AttributeValueKind KindOf(ulong id)
        {
            var definition = FindAttribute(id);
            if (definition == null || definition.ValueKind == (int)AttributeValueKind.None)
            {
                return AttributeValueKind.Int64;
            }

            return (AttributeValueKind)definition.ValueKind;
        }

        static AttributeDefinitionConfig FindAttribute(ulong id)
        {
            var found = FindIn(ProjectSession.OwnModule, id);
            if (found != null)
            {
                return found;
            }

            for (var i = 0; i < ProjectSession.Sources.Count; i++)
            {
                found = FindIn(ProjectSession.Sources[i].Module, id);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        static AttributeDefinitionConfig FindIn(SpellModuleData module, ulong id)
        {
            if (module == null)
            {
                return null;
            }

            for (var i = 0; i < module.Attributes.Count; i++)
            {
                var definition = module.Attributes[i];
                if (definition != null && definition.Id == id)
                {
                    return definition;
                }
            }

            return null;
        }
    }
}
