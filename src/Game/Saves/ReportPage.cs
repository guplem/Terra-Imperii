using Godot;
using Terra.Game.Interface;
using Terra.Game.Reports;
using Terra.Game.Shell;
using Terra.Play.Reports;

namespace Terra.Game.Saves;

/// <summary>
/// The player tells us an idea or a fault: one question, then a small form, and then the browser shows the issue before the
/// player sends it.
/// </summary>
internal abstract partial class MenuLayer
{
    private const float ReportWidth = 520;
    private const float ReportHigh = 110;

    // The words stay when the player looks something up in the city and comes back.
    private static Report _report = new(true, "", "");
    private static bool _hasSteps;

    /// <summary>What the game knows about its city, for a report.</summary>
    protected virtual IReadOnlyList<string> Facts => [];

    protected void ShowReport()
    {
        void Ask(bool isBug)
        {
            _report = _report with { IsBug = isBug };
            Go(ShowReportForm);
        }
        Page(
            Texts["menu.report"],
            Style.Paragraph(Texts["report.question"], ReportWidth, Style.Lead),
            Choice("report.bug", () => Ask(true), Style.Part),
            Choice("report.idea", () => Ask(false), Style.Part),
            Footer());
    }

    private void ShowReportForm()
    {
        var isBug = _report.IsBug;
        var send = Choice("report.send", SendReport, Style.Part, true);
        void Write(Report report)
        {
            _report = report;
            send.Disabled = !report.IsReady;
            send.Why = report.IsReady ? "" : Texts["report.empty"];
        }
        Write(_report);

        var title = Style.Field(_report.Title, Report.LongestTitle, ReportWidth);
        title.SetMeta(RobotKey, "report.title");
        title.TextChanged += text => Write(_report with { Title = text });
        title.TextChangeRejected += _ => Say(Texts["report.full"]);
        var steps = Style.Column(
            Style.Tight,
            Style.Text(Texts["report.steps"], Style.Lead),
            Area("report.steps", _report.Steps, text => Write(_report with { Steps = text })));
        steps.Visible = isBug && _hasSteps;
        List<Control> parts =
        [
            Style.Column(Style.Tight, Style.Text(Texts["report.title"], Style.Lead), title),
            Style.Column(
                Style.Tight,
                Style.Text(Texts[isBug ? "report.what.bug" : "report.what.idea"], Style.Lead),
                Area("report.what", _report.What, text => Write(_report with { What = text }))),
        ];
        if (isBug)
        {
            parts.Add(ChoiceStrip.Line(Style.Text(Texts["report.again"], Style.Lead), YesOrNo(steps), ReportWidth));
            parts.Add(steps);
        }
        parts.Add(Style.Paragraph(Texts["report.help"], ReportWidth, Style.Body, Style.SoftInk));
        Page(Texts[isBug ? "report.bug.title" : "report.idea.title"], [.. parts, Footer(send)]);
        _before = ShowReport;
        title.CallDeferred(Control.MethodName.GrabFocus);
    }

    // The steps come only after a yes, so the form is small for who does not know them. A "no" by mistake keeps their words.
    private static ChoiceStrip YesOrNo(Control steps)
    {
        StoneButton? yes = null, no = null;
        void Take(bool isKnown)
        {
            steps.Visible = isKnown;
            (_hasSteps, yes!.IsActive, no!.IsActive) = (isKnown, isKnown, !isKnown);
        }
        yes = ChoiceStrip.Step("report.again.yes", Texts["report.again.yes"], () => Take(true), steps.Visible);
        no = ChoiceStrip.Step("report.again.no", Texts["report.again.no"], () => Take(false), !steps.Visible);
        return new([yes, no]);
    }

    private TextEdit Area(string key, string text, Action<string> write)
    {
        var area = Style.Area(text, ReportWidth, ReportHigh);
        area.SetMeta(RobotKey, key);
        area.TextChanged += () =>
        {
            if (area.Text.Length > Report.LongestText)
            {
                var (line, column) = (area.GetCaretLine(), area.GetCaretColumn());
                area.Text = area.Text[..Report.LongestText];
                area.SetCaretLine(line);
                area.SetCaretColumn(column);
                Say(Texts["report.full"]);
            }
            write(area.Text);
        };
        return area;
    }

    private void SendReport()
    {
        if (!_report.IsReady)
        {
            return;
        }
        var link = ReportLink.Of(_hasSteps ? _report : _report with { Steps = "" }, Diary.Parts(Facts));
        Go(() => ShowSent(link, WebLink.OpenLong("report.send", link)));
    }

    private void ShowSent(string link, bool isOpen)
    {
        Page(
            Texts[isOpen ? "report.sent.title" : "report.closed.title"],
            Style.Paragraph(Texts[isOpen ? "report.sent" : "report.closed"], ReportWidth, Style.Lead),
            Style.Row(
                Style.Near,
                Choice("report.open", () => Go(() => ShowSent(link, WebLink.OpenLong("report.open", link))), Style.Name),
                Choice("report.copy", () =>
                {
                    DisplayServer.ClipboardSet(link);
                    Say(Texts["report.copied"]);
                }, Style.Name)),
            Footer(Choice("report.done", () =>
            {
                (_report, _hasSteps) = (new(true, "", ""), false);
                Go(ShowFirst);
            }, Style.Name, true)));
        _before = ShowReportForm;
    }
}
