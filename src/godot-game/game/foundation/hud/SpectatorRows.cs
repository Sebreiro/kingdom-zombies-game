using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Hud;

/// <summary>
/// Shows one button for each teammate that a spectator can follow, in the order of the player slots. A teammate who did
/// not change keeps his button, and with it the focus, when another one comes, goes or takes a new survivor.
/// </summary>
internal sealed class SpectatorRows
{
    internal SpectatorRows(VBoxContainer list, MainThreadGateway gateway, Func<SpectatorTeammate, Button> build)
    {
        _list = list;
        _gateway = gateway;
        _build = build;
    }

    internal void Show(ImmutableArray<SpectatorTeammate> teammates, SpectatorTeammate? followed)
    {
        _gateway.RequireThread();
        foreach (SpectatorTeammate gone in _rows.Keys.Except(second: teammates).ToArray())
        {
            if (_rows.Remove(key: gone, value: out Button? obsolete))
            {
                _list.RemoveChild(node: obsolete);
                obsolete.QueueFree();
            }
        }

        for (int index = 0; index < teammates.Length; index++)
        {
            SpectatorTeammate player = teammates[index];
            if (!_rows.TryGetValue(key: player, value: out Button? row))
            {
                row = _build(arg: player);
                _list.AddChild(node: row);
                _rows.Add(key: player, value: row);
            }

            if (row.GetIndex() != index)
            {
                _list.MoveChild(childNode: row, toIndex: index);
            }

            row.ThemeTypeVariation = followed?.Same(other: player) == true ? "CurrentButton" : "";
        }
    }

    private readonly VBoxContainer _list;
    private readonly MainThreadGateway _gateway;
    private readonly Func<SpectatorTeammate, Button> _build;
    private readonly Dictionary<SpectatorTeammate, Button> _rows = [];
}
