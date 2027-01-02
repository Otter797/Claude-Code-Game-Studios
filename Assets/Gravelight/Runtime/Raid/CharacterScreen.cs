using System;
using Gravelight.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Gravelight.Raid
{
    /// <summary>One class, skill or perk to choose.</summary>
    public struct ChoiceView
    {
        public string Title;
        /// <summary>What it does, in a line.</summary>
        public string Detail;
        /// <summary>The key it is on once chosen ("Q"); null for none.</summary>
        public string Key;
        /// <summary>What learning it costs, while it is not known yet ("120 gold"); null for none.</summary>
        public string Price;
        public bool Selected;
        public bool Available;
    }

    /// <summary>Everything the character page shows.</summary>
    public struct CharacterView
    {
        public ChoiceView[] Classes;
        public string ClassName, ClassSummary;
        /// <summary>What armour the class can wear; null for none.</summary>
        public string Wears;
        public ChoiceView[] Skills;
        /// <summary>How many of the skills are chosen ("2 of 2").</summary>
        public string SkillNote;
        public ChoiceView[] Perks;
        /// <summary>How many of the perks are chosen ("2 of 2").</summary>
        public string PerkNote;
    }

    /// <summary>
    /// The character page (display only): the figure on the left, and on the right the classes and the chosen one's skills and perks. It
    /// raises what was clicked; the raid session decides what changes and calls <see cref="Show"/> again.
    /// </summary>
    public sealed class CharacterScreen
    {
        /// <summary>Where on the page the figure stands, from its left.</summary>
        public const float FigureX = 410f;
        private const int Classes = 4, Rows = 5;
        private const float Left = 828f, Top = 92f, Wide = 1006f, Margin = 28f;
        private const float RowHigh = 56f, RowApart = 63f;
        private static readonly string[] Keys = { "Q", "E" };

        private sealed class Row
        {
            public Button Button;
            public Text Name, Detail, Price;
            public readonly GameObject[] Caps = new GameObject[Keys.Length];
        }

        private readonly RectTransform _panel;
        private readonly Button[] _classes = new Button[Classes];
        private readonly Text[] _classNames = new Text[Classes];
        private readonly Row[] _skills = new Row[Rows], _perks = new Row[Rows];
        private readonly Text _className, _wears, _summary, _skillNote, _perkNote;

        /// <summary>A class was clicked (index into the roster).</summary>
        public event Action<int> ClassClicked;
        /// <summary>A skill was clicked (index into the class's kit).</summary>
        public event Action<int> SkillClicked;
        /// <summary>A perk was clicked (index into the class's kit).</summary>
        public event Action<int> PerkClicked;

        /// <summary>The page.</summary>
        public RectTransform Panel => _panel;
        /// <summary>The button of the class at <paramref name="index"/> in the roster (for gamepad selection and tests).</summary>
        public Button Class(int index) => _classes[index];

        /// <summary>Builds the page on <paramref name="canvas"/> (hidden).</summary>
        public CharacterScreen(RectTransform canvas)
        {
            _panel = MenuKit.MakePage(canvas, "CharacterPanel", out RectTransform on);
            MenuKit.Veil(_panel, false, 0f, 0.3f, 0.12f, 0f, 0.84f, 0f, 1f, 0.55f);
            MenuKit.Veil(_panel, true, 0f, 0.5f, 0.14f, 0.08f, 0.32f, 0.06f, 0.44f, 0.94f, 1f, 0.98f);
            _className = MenuKit.OnPicture(MenuKit.Heading(on, "ClassName", "", 34, MenuKit.Bright, 72f, Top, 400f));
            _wears = MenuKit.OnPicture(MenuKit.Words(on, "Wears", "", 19, MenuKit.Body, 72f, Top + 48f, 400f));

            const float classHigh = 56f, apart = 12f, classWide = (Wide - (Classes - 1) * apart) / Classes;
            float y = Top + 22f, skills = y + classHigh + 62f, perks = skills + 42f + Rows * RowApart + 14f;
            MenuKit.Panel(on, "Choices", Left - Margin, Top, Wide + 2f * Margin, perks + 42f + Rows * RowApart + 12f - Top);
            for (int i = 0; i < Classes; i++)
            {
                int index = i;
                _classes[i] = MenuKit.PlainButton(on, "Class" + i, "", 26, Left + i * (classWide + apart), y, classWide, classHigh, out _classNames[i]);
                _classes[i].onClick.AddListener(() => ClassClicked?.Invoke(index));
            }
            _summary = MenuKit.Words(on, "Summary", "", 20, MenuKit.Body, Left, y + classHigh + 14f, Wide);

            _skillNote = Header(on, "Skills", skills);
            _perkNote = Header(on, "Perks", perks);
            for (int i = 0; i < Rows; i++)
            {
                int index = i;
                _skills[i] = MakeRow(on, "Skill" + i, skills + 42f + i * RowApart);
                _skills[i].Button.onClick.AddListener(() => SkillClicked?.Invoke(index));
                _perks[i] = MakeRow(on, "Perk" + i, perks + 42f + i * RowApart);
                _perks[i].Button.onClick.AddListener(() => PerkClicked?.Invoke(index));
            }
            _panel.gameObject.SetActive(false);
        }

        // A heading with a quiet note at its right end.
        private static Text Header(RectTransform on, string text, float y)
        {
            MenuKit.Heading(on, text + "Header", text, 23, MenuKit.Subhead, Left, y, 300f);
            return MenuKit.Words(on, text + "Note", "", 18, MenuKit.Quiet, Left + Wide - 400f, y + 4f, 400f, TextAnchor.MiddleRight);
        }

        private static Row MakeRow(RectTransform on, string name, float y)
        {
            const float nameLeft = 58f, detailLeft = 318f;
            var row = new Row { Button = MenuKit.PlainButton(on, name, "", 20, Left, y, Wide, RowHigh, out _) };
            var face = (RectTransform)row.Button.transform;
            for (int k = 0; k < Keys.Length; k++)
            {
                RectTransform cap = MenuKit.Empty(face, "Cap" + Keys[k]);
                MenuKit.Place(cap, 17f, 13f, 30f, 30f);
                MenuKit.Key(cap, Keys[k], 0f, 0f);
                row.Caps[k] = cap.gameObject;
            }
            row.Name = MenuKit.Heading(face, "Name", "", 24, MenuKit.Bright, nameLeft, (RowHigh - 36f) * 0.5f, detailLeft - nameLeft);
            row.Detail = MenuKit.Words(face, "Detail", "", 19, MenuKit.Body, detailLeft, (RowHigh - 28.5f) * 0.5f, Wide - detailLeft - 20f);
            row.Price = MenuKit.Words(face, "Price", "", 19, MenuKit.Gold, Wide - 320f, (RowHigh - 28.5f) * 0.5f, 300f, TextAnchor.MiddleRight);
            return row;
        }

        /// <summary>Updates every word and colour.</summary>
        public void Show(CharacterView v)
        {
            _className.text = v.ClassName;
            _wears.text = v.Wears ?? "";
            for (int i = 0; i < Classes; i++)
            {
                bool shown = v.Classes != null && i < v.Classes.Length;
                _classes[i].gameObject.SetActive(shown);
                if (!shown) continue;
                ChoiceView view = v.Classes[i];
                MenuKit.Mark(_classes[i], view.Selected, view.Available);
                _classNames[i].text = view.Title;
                _classNames[i].color = view.Selected ? MenuKit.Bright : view.Available ? MenuKit.Idle : MenuKit.Off;
            }
            _summary.text = v.ClassSummary;
            _skillNote.text = v.SkillNote;
            _perkNote.text = v.PerkNote;
            Fill(_skills, v.Skills);
            Fill(_perks, v.Perks);
        }

        private static void Fill(Row[] rows, ChoiceView[] views)
        {
            for (int i = 0; i < rows.Length; i++)
            {
                Row row = rows[i];
                bool shown = views != null && i < views.Length;
                row.Button.gameObject.SetActive(shown);
                if (!shown) continue;
                ChoiceView view = views[i];
                MenuKit.Mark(row.Button, view.Selected, view.Available);
                row.Name.text = view.Title;
                row.Name.color = view.Selected ? MenuKit.Bright : view.Available ? MenuKit.Idle : MenuKit.Off;
                row.Detail.text = view.Detail;
                row.Detail.color = view.Selected ? MenuKit.Body : view.Available ? MenuKit.Quiet : MenuKit.Off;
                row.Price.text = view.Price ?? "";
                for (int k = 0; k < Keys.Length; k++) row.Caps[k].SetActive(view.Key == Keys[k]);
            }
        }
    }
}
