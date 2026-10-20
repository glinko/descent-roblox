--!strict
local changed = Instance.new("BindableEvent")
local current: string? = nil
local base: string? = nil
local UIState = {Changed = changed.Event}
function UIState.Get(): string? return current or base end
function UIState.SetBase(name: string?) base = name; changed:Fire(UIState.Get()) end
function UIState.Open(name: string?) current = name; changed:Fire(UIState.Get()) end
function UIState.Toggle(name: string) UIState.Open(if current == name then nil else name) end
return UIState
