namespace MaskedEdit;

/// <summary>Позиция маски: литерал или редактируемый слот с правилом ввода.</summary>
public sealed class MaskSlot
{
    public bool IsLiteral { get; init; }
    public char Literal { get; init; }
    public char MaskChar { get; init; }
    public bool Required { get; init; }

    public bool Accepts(char c) => MaskChar switch
    {
        '0' => char.IsDigit(c),
        '9' => char.IsDigit(c) || c == ' ',
        '#' => char.IsDigit(c) || c == ' ' || c == '+' || c == '-',
        'L' => char.IsLetter(c),
        '?' => char.IsLetter(c) || c == ' ',
        'A' => char.IsLetterOrDigit(c),
        'a' => char.IsLetterOrDigit(c) || c == ' ',
        '&' => !char.IsControl(c),
        'C' => !char.IsControl(c),
        _ => false,
    };
}

/// <summary>Разбор маски и правила ввода (совместимо с WinForms MaskedTextBox, базовый набор).</summary>
public static class MaskParser
{
    public static MaskSlot[] Parse(string mask)
    {
        var slots = new List<MaskSlot>();
        for (int i = 0; i < mask.Length; i++)
        {
            char c = mask[i];
            if (c == '\\' && i + 1 < mask.Length)
            {
                slots.Add(new MaskSlot { IsLiteral = true, Literal = mask[++i] });
                continue;
            }
            if (IsMaskChar(c))
                slots.Add(new MaskSlot { MaskChar = c, Required = IsRequired(c) });
            else
                slots.Add(new MaskSlot { IsLiteral = true, Literal = c });
        }
        return slots.ToArray();
    }

    public static bool IsMaskChar(char c) => c is '0' or '9' or '#' or 'L' or '?' or 'A' or 'a' or '&' or 'C';

    public static bool IsRequired(char c) => c is '0' or 'L' or 'A' or '&';

    public static string Template(MaskSlot[] slots, char prompt)
    {
        var chars = new char[slots.Length];
        for (int i = 0; i < slots.Length; i++)
            chars[i] = slots[i].IsLiteral ? slots[i].Literal : prompt;
        return new string(chars);
    }
}