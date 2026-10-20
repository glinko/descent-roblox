--!strict
-- Run in Edit after opening a saved local place to restore its art preview.
-- DataModel-scoped meshes are rebuilt by ServerBootstrap for every Play session.
assert(not game:GetService("RunService"):IsRunning(), "Use the server bootstrap during Play")
local source = game.ServerScriptService.Services.AssetVisualService:Clone()
source.Name = "CC0EditPreview"; source.Parent = game.ServerStorage
local visuals = require(source)
local templates = visuals.BuildTemplates()
local art = visuals.ApplyScene(templates)
source:Destroy()
local shipSource = game.ServerScriptService.Services.DefaultShipVisualService:Clone()
shipSource.Name = "DefaultShipEditPreview"; shipSource.Parent = game.ServerStorage
require(shipSource).BuildTemplate()
shipSource:Destroy()
local fleetSource=game.ServerScriptService.Services.FleetVisualService:Clone()
fleetSource.Name="FleetEditPreview";fleetSource.Parent=game.ServerStorage
require(fleetSource).Start();fleetSource:Destroy()
local reactorSource = game.ServerScriptService.Services.ReactorVisualService:Clone()
reactorSource.Name = "ReactorEditPreview"; reactorSource.Parent = game.ServerStorage
local reactor = require(reactorSource)
reactor.Apply(reactor.BuildTemplate())
reactorSource:Destroy()
local stationSource = game.ServerScriptService.Services.StationTextureService:Clone()
stationSource.Name = "StationTextureEditPreview"; stationSource.Parent = game.ServerStorage
local station = require(stationSource)
local texturedFaces = station.Apply(station.BuildContents())
stationSource:Destroy()
return {templates = #templates:GetChildren(), decorativeMeshes = #art:GetChildren(), texturedFaces = texturedFaces}
