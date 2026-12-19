// Dynamic text is painted within a normal menu row, so WinForms never uses
// the project's length or the number of Discord lines to size the menu.
sealed class SummaryRow : ToolStripMenuItem
{
    string caption = "";
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    internal string Caption
    {
        get => caption;
        set
        {
            caption = value;
            AccessibleName = value;
            Invalidate();
        }
    }

    public SummaryRow()
    {
        Enabled = false;
        Text = " ";
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        int left = (int)Math.Round(e.Graphics.DpiX / 96f * 32);
        var bounds = new Rectangle(left, 0, Math.Max(0, Width - left - 6), Height);
        TextRenderer.DrawText(e.Graphics,caption,Font,bounds,SystemColors.MenuText,
            TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
            TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }
}

sealed class MenuSummary
{
    public readonly SummaryRow Status = new() { Caption = "Uruchamianie…" };
    readonly SummaryRow first = new(), second = new();

    public void AddTo(ContextMenuStrip menu)
    {
        menu.Items.AddRange(new ToolStripItem[] { Status, first, second });
    }

    public void Update(Presence[] items, bool showProject, bool showLimit)
    {
        string Title(Presence p)
        {
            var model = Card.ModelName(p);
            return model.Length == 0 ? p.App : model;
        }
        string Usage(Presence p) => !showLimit || p.App is not ("Codex" or "Claude Code")
            ? "" : p.HasLimit ? $"Zużyto {p.Used:0.#}% limitu 5 h" : "Limit 5 h • brak danych";
        string Compact(Presence p)
        {
            var usage = !showLimit ? "" : p.HasLimit ? $" · zużyto {p.Used:0.#}%" : " · brak danych";
            return Title(p) + usage + p.Details(showProject)[p.App.Length..];
        }
        if (items.Length == 2)
        {
            first.Caption = Compact(items[0]);
            second.Caption = Compact(items[1]);
        }
        else if (items.Length == 1)
        {
            var p = items[0];
            var project = p.Details(showProject)[p.App.Length..];
            first.Caption = Title(p) + project;
            second.Caption = Usage(p) is {Length: > 0} usage ? usage : "Aktywność • " + p.App;
        }
        else
        {
            first.Caption = "Brak aktywności";
            second.Caption = "";
        }
    }
}
