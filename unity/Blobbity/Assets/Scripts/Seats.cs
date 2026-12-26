namespace Blobbity.Player
{

using System;
using Blobbity.App;
using Blobbity.Rules;

// What the player calls a seat, and where it sits, in one place.
internal static class Seats
{
    public static string NameOf(SeatId seat) => Lang.Get("seat.name", ("seat", seat.Value));

    // A seat's position in turn order, which also picks its critter colour. view.Claims lists every seat once, in fixed seat order.
    public static int IndexOf(SeatView view, SeatId seat)
    {
        for (var i = 0; i < view.Claims.Count; i++)
        {
            if (view.Claims[i].Seat.Equals(seat))
            {
                return i;
            }
        }

        throw new ArgumentException("That seat is not at the table.", nameof(seat));
    }
}
}
