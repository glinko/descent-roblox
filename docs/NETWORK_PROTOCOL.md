# Network protocol

This document is a contract for later milestones, not a request to create RemoteEvents in M0.

## Message direction

Client to server messages express input or intent. The client never reports authoritative outcomes such as damage dealt, a pickup collected, a kill, or score awarded.

| Message | Direction | Planned transport | Server responsibility |
|---|---|---|---|
| ShipInput | Client → Server | UnreliableRemoteEvent after M3 design review | Validate shape, range, rate, player/ship state; use as input only |
| FirePrimary | Client → Server | RemoteEvent | Check alive state, cooldown, origin, aim, and perform authoritative raycast |
| CollectPickup intent, if needed | Client → Server | RemoteEvent | Recheck pickup existence, distance, availability, and effect |
| MatchState | Server → Client | RemoteEvent | Send canonical state and timer |
| PlayerKilled / ScoreUpdated | Server → Client | RemoteEvent | Publish server-decided results |
| FX | Server → Client | RemoteEvent or local cosmetic prediction | Cosmetic only; never changes gameplay |

Exact payload types and rate limits must be specified before M2/M3 implementation.

## Validation rules

- Reject malformed, NaN, infinite, out-of-range, and stale inputs.
- Apply server-side per-player rate limits.
- Derive player identity from the remote sender, never from a client-supplied user id.
- Resolve muzzle and origin from the authoritative ship; reject impossible origins.
- Check cooldown/ammunition server-side.
- Perform server raycast and apply damage on the server.
- Revalidate pickup distance and availability on the server.
- Ignore or log invalid requests without changing gameplay state.

UnreliableRemoteEvent is suitable only for frequent replaceable input snapshots. Reliable RemoteEvents carry discrete actions and outcomes. Reconfirm current Roblox API behavior before implementing networking.
