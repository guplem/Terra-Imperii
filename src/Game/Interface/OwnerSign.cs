using Godot;
using Terra.Play.Cities;

namespace Terra.Game.Interface;

/// <summary>Whose a thing is: the flag of the city and its name. It is the same sign at the pointer and over a far city.</summary>
internal sealed partial class OwnerSign : HBoxContainer
{
    private readonly FlagSign _flag = new(CityFlag.Unknown, 18);
    private readonly Label _name = Style.Text("", Style.Lead, Style.Ink);

    public OwnerSign()
    {
        Style.Quiet(this);
        AddThemeConstantOverride("separation", 6);
        AddChild(_flag);
        AddChild(_name);
    }

    public void Show(CityFlag flag, string name)
    {
        if (_flag.Flag != flag)
        {
            _flag.Flag = flag;
        }
        _name.Text = name;
    }
}
