--!strict
local UserInputService = game:GetService("UserInputService")
local Theme = require(script.Parent.UITheme)
local UIState = require(script.Parent.UIState)
local Credits = {}
function Credits.Start()
	local gui, canvas = Theme.Screen("AssetCredits", 61)
	local panel = Theme.Panel(canvas, "CreditsPanel", UDim2.fromScale(0.5, 0.5), UDim2.fromOffset(620, 445))
	panel.AnchorPoint = Vector2.new(0.5, 0.5)
	local title = Theme.Label(panel, "Title", UDim2.fromOffset(22, 16), UDim2.fromOffset(576, 28), "ASSET CREDITS", 22)
	title.TextColor3 = Theme.Cyan
	local scroll=Instance.new("ScrollingFrame");scroll.Name="AuthorsScroll";scroll.Position=UDim2.fromOffset(22,58);scroll.Size=UDim2.fromOffset(576,340)
	scroll.BackgroundTransparency=1;scroll.BorderSizePixel=0;scroll.Active=true;scroll.ScrollBarThickness=4
	scroll.CanvasSize=UDim2.fromOffset(0,0);scroll.AutomaticCanvasSize=Enum.AutomaticSize.Y;scroll.Parent=panel
	local text = Theme.Label(scroll, "Authors", UDim2.fromOffset(0,0), UDim2.new(1,-10,0,0),
		"Spaceship — Darren McNerney 3D / CC BY 4.0\nhttps://sketchfab.com/3d-models/spaceship-70e786969e70447c86bc4168df8ccbcd\nAdapted: components merged, hull scale, 512px albedo; PBR maps omitted.\n\nSciFi Reactor Core — iedalton / CC BY 4.0\nhttps://sketchfab.com/3d-models/scifi-reactor-core-b3fe00d6b73841a0b6b3a288efc03668\nAdapted: scale, orientation and materials.\nCC BY 4.0: https://creativecommons.org/licenses/by/4.0/\n\nEquipment / previous ship — Kenney, CC0\nhttps://kenney.nl/assets/space-kit\nStation panels / vents / crates — Quaternius, CC0\nhttps://quaternius.com/packs/modularscifimegakit.html", 15)
	text.TextWrapped = true; text.TextXAlignment = Enum.TextXAlignment.Left; text.TextYAlignment = Enum.TextYAlignment.Top
	text.Text="Striker / Brood Talon / Tideborne Hunter / Venom Crest / Aether Sphere\nOwner-supplied TRELLIS.2 / Blender Sharp release.\nAdapted: original sharp intact meshes, closed fragments and common hull fit. Published PBR: 4K intact color / 2K normals; separate 2K wreckage UV maps. Actual texture detail streams according to device resources.\nFlipbooks: owner-supplied procedural Blender artwork, original 1024px atlases.\n\n"..text.Text
	text.AutomaticSize=Enum.AutomaticSize.Y
	local close = Theme.Button(panel, "Close", UDim2.new(1, -130, 1, -38), UDim2.fromOffset(108, 26), "C CLOSE")
	close.TextSize = 14; close.Activated:Connect(function() UIState.Open(nil) end)
	UIState.Changed:Connect(function(name) gui.Enabled = name == "Credits" end)
	gui.Enabled = UIState.Get() == "Credits"
	UserInputService.InputBegan:Connect(function(input, processed)
		if not processed and input.KeyCode == Enum.KeyCode.C then UIState.Toggle("Credits") end
	end)
end
return Credits

