namespace ReceptyOks.Chat.Maui.Resources;

/// <summary>
/// Materializes the package theme into a page's resources: primitive defaults (colors, brushes)
/// are copied unless the host defines the same key, and derived resources (brushes/styles that
/// reference palette colors) are rebuilt against the <em>effective</em> palette so host overrides cascade.
/// </summary>
internal static class ChatTheme
{
    internal const string Gray400BrushKey = "ChatGray400Brush";
    internal const string ActionButtonKey = "ChatActionButton";
    internal const string ActionButtonDangerKey = "ChatActionButtonDanger";

    public static void Apply(ResourceDictionary target, ResourceDictionary? host, ResourceDictionary defaults)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(defaults);

        foreach (var (key, value) in defaults)
        {
            if (!HostDefines(host, key))
            {
                target[key] = value;
            }
        }

        Color Palette(string key) => (Color)(host is not null && host.TryGetValue(key, out var v) ? v : defaults[key]);

        if (!HostDefines(host, Gray400BrushKey))
        {
            target[Gray400BrushKey] = new SolidColorBrush(Palette("ChatGray400"));
        }

        Style actionButton;
        if (host is not null && host.TryGetValue(ActionButtonKey, out var hostStyle) && hostStyle is Style s)
        {
            actionButton = s;
        }
        else
        {
            actionButton = BuildActionButton(Palette);
            target[ActionButtonKey] = actionButton;
        }

        if (!HostDefines(host, ActionButtonDangerKey))
        {
            target[ActionButtonDangerKey] = BuildDangerButton(actionButton);
        }
    }

    private static bool HostDefines(ResourceDictionary? host, string key)
        => host is not null && host.TryGetValue(key, out _);

    private static AppThemeBinding Theme(Color light, Color dark) => new() { Light = light, Dark = dark };

    private static Style BuildActionButton(Func<string, Color> palette)
    {
        var pointerOver = new VisualState { Name = "PointerOver" };
        pointerOver.Setters.Add(new Setter
        {
            Property = VisualElement.BackgroundColorProperty,
            Value = Theme(palette("ChatGray200"), palette("ChatGray600")),
        });

        var pressed = new VisualState { Name = "Pressed" };
        pressed.Setters.Add(new Setter { Property = VisualElement.ScaleProperty, Value = 0.96 });
        pressed.Setters.Add(new Setter
        {
            Property = VisualElement.BackgroundColorProperty,
            Value = Theme(palette("ChatGray300"), palette("ChatGray500")),
        });

        var disabled = new VisualState { Name = "Disabled" };
        disabled.Setters.Add(new Setter { Property = VisualElement.OpacityProperty, Value = 0.5 });

        var commonStates = new VisualStateGroup { Name = "CommonStates" };
        commonStates.States.Add(new VisualState { Name = "Normal" });
        commonStates.States.Add(pointerOver);
        commonStates.States.Add(pressed);
        commonStates.States.Add(disabled);

        return new Style(typeof(Button))
        {
            Setters =
            {
                new Setter { Property = Button.FontAttributesProperty, Value = FontAttributes.Bold },
                new Setter { Property = Button.FontSizeProperty, Value = 13d },
                new Setter { Property = Button.TextColorProperty, Value = Theme(palette("ChatGray900"), palette("ChatGray100")) },
                new Setter { Property = VisualElement.BackgroundColorProperty, Value = Theme(palette("ChatGray100"), palette("ChatGray800")) },
                new Setter { Property = Button.BorderColorProperty, Value = Theme(palette("ChatGray200"), palette("ChatGray600")) },
                new Setter { Property = Button.BorderWidthProperty, Value = 1d },
                new Setter { Property = Button.CornerRadiusProperty, Value = 18 },
                new Setter { Property = VisualElement.HeightRequestProperty, Value = 36d },
                new Setter { Property = VisualElement.MinimumHeightRequestProperty, Value = 36d },
                new Setter { Property = Button.PaddingProperty, Value = new Thickness(12, 0, 14, 0) },
                new Setter
                {
                    Property = Button.ContentLayoutProperty,
                    Value = new Button.ButtonContentLayout(Button.ButtonContentLayout.ImagePosition.Left, 6),
                },
                new Setter
                {
                    Property = VisualStateManager.VisualStateGroupsProperty,
                    Value = new VisualStateGroupList { commonStates },
                },
            },
        };
    }

    private static Style BuildDangerButton(Style basedOn) => new(typeof(Button))
    {
        BasedOn = basedOn,
        Setters =
        {
            new Setter { Property = Button.TextColorProperty, Value = Theme(Color.FromArgb("#7F0000"), Color.FromArgb("#FFF5F5")) },
            new Setter { Property = VisualElement.BackgroundColorProperty, Value = Color.FromArgb("#1AEF5350") },
            new Setter { Property = Button.BorderColorProperty, Value = Color.FromArgb("#66EF5350") },
        },
    };
}
