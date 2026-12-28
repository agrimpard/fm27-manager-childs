// Liste déroulante maison : celle de Unity reprend le thème du jeu (texte blanc sur fond blanc).
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

namespace Fm27ManagerChildren;

sealed class Select
{
    static readonly Color Field = new(0.20f, 0.22f, 0.31f, 1f), Menu = new(0.14f, 0.15f, 0.23f, 1f), Chosen = new(0.43f, 0.11f, 0.82f, 1f);
    static Select _open;

    readonly Button _head;
    readonly ScrollView _menu;
    readonly TextField _filter;   // saisie des premières lettres, pour les longues listes
    string _filtered = "";
    bool _focus;
    List<string> _options = new();

    public int Index { get; private set; }
    public string Value => Index >= 0 && Index < _options.Count ? _options[Index] : "";

    public Select(VisualElement parent, List<string> options, int index)
    {
        _head = Row(parent, "", Field, () => Show(!Opened));
        _head.style.height = 34;
        _filter = new TextField();
        _filter.style.display = DisplayStyle.None;
        parent.Add(_filter);
        _menu = new ScrollView();
        _menu.style.maxHeight = 260;
        // Molette plus rapide pour les longues listes (pays) ; méthode peut-être absente du jeu.
        try { _menu.mouseWheelScrollSize = 400; } catch (Exception) { }
        _menu.style.backgroundColor = Menu;
        _menu.style.display = DisplayStyle.None;
        parent.Add(_menu);
        Set(options, index);
    }

    bool Opened => _menu.style.display.value == DisplayStyle.Flex;

    public void Set(List<string> options, int index)
    {
        _options = options;
        Index = options.Count == 0 ? -1 : Math.Clamp(index, 0, options.Count - 1);
        _head.text = $"{Value}   ▼";
        Show(false);
    }

    // À chaque image : la liste ouverte suit ce qui est tapé.
    public static void Tick()
    {
        if (_open == null || !_open.Opened) return;
        if (_open._focus) { _open._focus = false; _open._filter.Focus(); }
        var typed = _open._filter.value?.Trim() ?? "";
        if (typed == _open._filtered) return;
        _open._filtered = typed;
        _open.Fill();
    }

    void Show(bool open)
    {
        bool search = open && _options.Count > 20;
        _filter.value = _filtered = "";
        _filter.style.display = search ? DisplayStyle.Flex : DisplayStyle.None;
        _focus = search;
        _menu.Clear();
        _menu.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
        if (!open) return;
        if (_open != null && _open != this) _open.Show(false);   // une seule liste ouverte à la fois
        _open = this;
        Fill();
    }

    // Sans tenir compte des majuscules ni des accents : « etats » trouve « États-Unis ».
    public static bool Matches(string option, string typed) => CultureInfo.InvariantCulture.CompareInfo
        .IndexOf(option, typed, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;

    void Fill()
    {
        _menu.Clear();
        int shown = 0;
        for (int i = 0; i < _options.Count; i++)
        {
            int choice = i;
            if (_filtered.Length > 0 && !Matches(_options[i], _filtered)) continue;
            // Des milliers de clubs : on n'affiche que le début, la saisie affine.
            if (++shown > 100) { Row(_menu, "… tape des lettres pour affiner", Menu, () => { }); break; }
            Row(_menu, _options[i], i == Index ? Chosen : Menu, () => Set(_options, choice));
        }
    }

    static Button Row(VisualElement parent, string text, Color background, Action click)
    {
        var button = new Button(click) { text = text };
        button.style.backgroundColor = background;
        button.style.color = Color.white;
        button.style.fontSize = 15;
        button.style.marginLeft = 0; button.style.marginRight = 0; button.style.marginTop = 0; button.style.marginBottom = 0;
        button.style.paddingTop = 5; button.style.paddingBottom = 5;
        parent.Add(button);
        return button;
    }
}
