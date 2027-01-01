using Terra.Play.Words;
using Terra.Sim.Core;
using Terra.Sim.Goods;

namespace Terra.Play.Orders;

/// <summary>One row of the list.</summary>
/// <param name="Key">The same action has the same key at each look.</param>
/// <param name="Sign">The sign of the action.</param>
/// <param name="Title">The deed.</param>
/// <param name="Result">The consequence, or the reason why it is not possible.</param>
/// <param name="IsOff">The player can read it, but not choose it.</param>
public sealed record MenuRow(string Key, Answer Sign, string Title, string Result, bool IsOff = false)
{
    /// <summary>The people stay there, so the row has the pin.</summary>
    public bool HasPin { get; init; }
}

/// <summary>What the player chose: an answer to do now, or goods that still need a place.</summary>
public sealed record Chosen(Response? Response, Portion? Portion);

/// <summary>
/// The list of a long right click. "Take something" opens the next steps in the same list: the good, the amount and the
/// place. The game goes on while it is open, so a row that is no longer possible turns grey and stays where it is.
/// </summary>
public sealed class DeedMenu(Texts texts, SmartClick click)
{
    private const string Place = "place";
    private const string Home = "home";
    private const string More = "more";
    private const string Walk = "order.go";

    private int[] _selected = [];
    private int _target;
    private Position _ground = new(0, 0);
    private Good _good;
    private int _each;
    private int _page;
    private int _version;
    private Dictionary<string, Response?> _responses = [];

    // The deed of the first row, or empty while it is a refusal. The place can change, and then the first answer is another
    // deed. The player did not choose that one.
    private string? _deed;

    public bool IsOpen { get; private set; }

    public IReadOnlyList<MenuRow> Rows { get; private set; } = [];

    /// <summary>Opens the list. It is false when there is nothing to choose: then a quick click does the same.</summary>
    public bool Open(IReadOnlyList<int> selected, int target, Position ground, int version = 0)
    {
        (_selected, _target, _ground, _good, _each, _page) = ([.. selected], target, ground, Good.None, 0, 0);
        _version = version;
        Rows = Fresh();
        IsOpen = Rows.Count > 1;
        return IsOpen;
    }

    /// <summary>The people of the list are the selected ones, so another selection closes it.</summary>
    /// <param name="version">The version of the selection now.</param>
    public void Follow(int version)
    {
        if (IsOpen && version != _version)
        {
            Close();
        }
    }

    public void Close() => (IsOpen, Rows) = (false, []);

    /// <summary>One step back: from the amounts to the goods, and from the first list to the city.</summary>
    public void Back()
    {
        if (_each > 0)
        {
            _each = 0;
        }
        else if (_good != Good.None)
        {
            _good = Good.None;
        }
        else if (_page > 0)
        {
            _page = 0;
        }
        else
        {
            Close();
            return;
        }
        Show();
    }

    // Each new page comes from here. The game goes on, so a page can be empty now. Then the page before it comes, and an open
    // list always has a row.
    private void Show()
    {
        Rows = Fresh();
        if (Rows.Count == 0)
        {
            Back();
        }
    }

    /// <summary>Asks the rules again. Each row keeps its place.</summary>
    public void Refresh()
    {
        if (!IsOpen)
        {
            return;
        }
        var now = Now(true).ToDictionary(row => row.Key);
        Rows = [.. Rows.Select(row => now.GetValueOrDefault(row.Key) ?? row with { IsOff = true, Result = texts["deed.row.gone"] })];
    }

    /// <summary>The player chose a row. It is null when the list shows its next step or the row is not possible.</summary>
    public Chosen? Choose(int number)
    {
        // A grey row can become possible at this moment, but the player read that it is not.
        var wasOff = number < 0 || number >= Rows.Count || Rows[number].IsOff;
        Refresh();
        if (wasOff || Rows[number].IsOff)
        {
            return null;
        }
        var key = Rows[number].Key;
        if (_each > 0)
        {
            var portion = new Portion(_target, _good, _each);
            Close();
            return key == Place ? new(null, portion) : new(_responses[key], null);
        }
        if (_good != Good.None)
        {
            _each = int.Parse(key, System.Globalization.CultureInfo.InvariantCulture);
        }
        else if (_page > 0)
        {
            (_good, _page) = key == More ? (Good.None, _page + 1) : (Enum.Parse<Good>(key), _page);
        }
        else if (key == SmartClick.TakeKey)
        {
            _page = 1;
        }
        else
        {
            var response = _responses[key];
            Close();
            return new(response, null);
        }
        Show();
        return null;
    }

    private List<MenuRow> Fresh()
    {
        _deed = null;
        return Now(false);
    }

    // For the rows of an open list, the answer has more than fits: each good and each amount that is possible.
    private List<MenuRow> Now(bool isAgain)
    {
        _responses = [];
        return _each > 0 ? Places() : _good != Good.None ? Amounts(isAgain) : _page > 0 ? Goods(isAgain) : Actions();
    }

    private List<MenuRow> Actions()
    {
        List<MenuRow> rows = [];
        foreach (var choice in click.All(_selected, _target, _ground))
        {
            if (KeyOf(choice) is { } key)
            {
                rows.Add(Of(key, choice.Response));
            }
        }
        return rows;
    }

    // The row for an action, or null when no row shows it.
    private string? KeyOf(Choice choice)
    {
        if (choice.Response is not { } response || response.Answer == Answer.No)
        {
            if (choice.Key == SmartClick.First)
            {
                _deed ??= "";
            }
            return choice.Key;
        }
        var deed = DeedOf(response);
        if (choice.Key != SmartClick.First)
        {
            return deed == Walk && _deed == Walk ? SmartClick.First : choice.Key;
        }
        if (_deed is null || (_deed.Length == 0 && deed != Walk))
        {
            _deed = deed;
        }
        return _deed == deed ? SmartClick.First
            : deed == Walk ? SmartClick.WaitKey
            : response.Answer == Answer.Carry ? SmartClick.PutKey
            : null;
    }

    // The number of people can change these words, but the deed is the same.
    private static string DeedOf(Response response) => response.Text switch
    {
        "order.work-some" => "order.work",
        _ => response.Text,
    };

    private MenuRow Of(string key, Response? response)
    {
        _responses[key] = response;
        if (response is null)
        {
            return new(key, Answer.Carry, texts["deed.row.take"], texts["deed.row.take.then"]);
        }
        var told = click.Words(texts).Of(response, _target, _selected.Length);
        return told.IsRefused
            ? new(key, Answer.No, key == SmartClick.First ? told.Title : texts[$"deed.row.{key}"], key == SmartClick.First ? "" : told.Title, true)
            : new(key, told.Sign, told.Title, told.Result) { HasPin = told.HasPin };
    }

    // More goods than rows go on the next page, and after the last page comes the first one.
    private List<MenuRow> Goods(bool isAgain)
    {
        // Nobody can take a good that is too heavy for all of them, and who leaves the city takes nothing.
        var all = click.Offers(_target).Where(item => click.Most(_selected, _target, item.Good) > 0).ToArray();
        if (isAgain)
        {
            // Without goods there is no next page.
            return all.Length == 0 ? [] : [.. all.Select(Of), new(More, Answer.Go, texts["deed.row.more"], "")];
        }
        if (all.Length <= SmartClick.MostChoices)
        {
            return [.. all.Select(Of)];
        }
        const int each = SmartClick.MostChoices - 1;
        var page = (_page - 1) % ((all.Length + each - 1) / each);
        return [.. all.Skip(page * each).Take(each).Select(Of), new(More, Answer.Go, texts["deed.row.more"], "")];

        MenuRow Of((Good Good, int Amount) item) => new($"{item.Good}", Answer.Carry, Upper(texts[$"good.{item.Good}"]), texts["deed.good.there", texts[$"units.{item.Good}", item.Amount]]);
    }

    private List<MenuRow> Amounts(bool isAgain) =>
        [.. (isAgain ? Enumerable.Range(1, Math.Max(0, click.Most(_selected, _target, _good))) : click.Amounts(_selected, _target, _good)).Select(amount => new MenuRow($"{amount}", Answer.Carry, texts[$"units.{_good}", amount], _selected.Length > 1 ? texts["deed.each"] : ""))];

    private List<MenuRow> Places()
    {
        if (click.Most(_selected, _target, _good) <= 0)
        {
            return [];
        }
        var portion = new Portion(_target, _good, _each);
        return
        [
            .. _each == 1 && GoodKinds.IsTool(_good) ? [Of(SmartClick.HoldKey, click.Hold(_selected, portion))] : Array.Empty<MenuRow>(),
            click.Home(_selected) is { } home ? Of(Home, click.Bring(_selected, portion, home.Id)) : new(Home, Answer.No, texts["deed.row.home"], texts["deed.no-home"], true),
            new(Place, Answer.Carry, texts["deed.row.place"], texts["deed.row.place.then"]),
        ];
    }

    private static string Upper(string name) => name[..1].ToUpperInvariant() + name[1..];
}
