using FairyGUI;
using GameContentEditor;
using RebornFrame.Spell;
using UnityEngine;

namespace UILogic
{
    /// <summary>编辑一条技能的准入公式。目标和来源都是准备施法的单位。</summary>
    public class PanelAdmission : FguiPanelBase
    {
        const string Package = "PackageSpell";
        const string Panel = "PanelAdmission";

        FormulaField _formula;
        ulong _spellId;
        bool _filling;

        public static bool Show(ulong spellId)
        {
            if (!PanelLayer.Published(Package, Panel))
            {
                Debug.LogWarning("PackageSpell 里还没有 PanelAdmission，先在 FairyGUI 发布技能包。");
                return false;
            }

            FGUIPanelManager.Instance.ShowPanel<PanelAdmission>(
                Package,
                Panel,
                new object[] { spellId },
                ShowTypeEnum.OverCurrent);
            return true;
        }

        public override void Start(object[] data)
        {
            var view = FGUIComponent;
            _spellId = data != null && data.Length > 0 && data[0] is ulong id ? id : 0;
            PanelLayer.Mask(view, Leave);
            var cancel = view.GetChild("btnCancel") as GButton;
            if (cancel != null)
                cancel.onClick.Set(Leave);
            var formula = view.GetChild("formula") as GComponent;
            _formula = FormulaField.Bind(formula, "spell-admission:" + _spellId);
            if (_formula != null)
            {
                _formula.SetTitle("准入");
                _formula.SetPrompt("标签(目标, 0:1)");
                _formula.Changed = Commit;
            }

            Fill();
        }

        public override void OnClose()
        {
            Commit();
            FormulaField.ForgetPrefix("spell-admission:" + _spellId);
            _formula = null;
        }

        void Fill()
        {
            if (_formula == null)
                return;
            var spell = Current();
            _filling = true;
            _formula.SetText(FormulaField.Shown(spell == null ? "" : spell.AdmissionCondition));
            _filling = false;
        }

        SpellData Current()
        {
            var own = ProjectSession.FindSpell(ProjectSession.OwnModule, _spellId);
            if (own != null)
                return own;
            for (var i = 0; i < ProjectSession.Sources.Count; i++)
            {
                var found = ProjectSession.FindSpell(ProjectSession.Sources[i].Module, _spellId);
                if (found != null)
                    return found;
            }

            return null;
        }

        void Commit()
        {
            if (_filling || _formula == null || _spellId == 0)
                return;
            var spell = ProjectSession.EnsureOwnSpell(_spellId);
            if (spell == null)
                return;
            var text = _formula.Text ?? "";
            if (text == (spell.AdmissionCondition ?? ""))
                return;
            spell.AdmissionCondition = text;
            if (ProjectSession.IsOpen)
                ProjectSession.Save();
        }

        static void Leave()
        {
            FGUIPanelManager.Instance.Back();
        }
    }
}
