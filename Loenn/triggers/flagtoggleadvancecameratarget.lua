local enums = require("consts.celeste_enums")
local triggers = require("triggers")

local myballstrigger = {}

myballstrigger.name = "AmbrosiaHelper/FlagToggleAdvanceCameraTargetTrigger"
myballstrigger.category = "camera"
myballstrigger.triggerText = function(room,tg)
    local disptxt = triggers.getDrawableDisplayText(tg)
    if tg.flagX ~= "" then disptxt ..= "\n(x="..(tg.invertedX and "!" or "")..tg.flagX..")" end
    if tg.flagY ~= "" then disptxt ..= "\n(y="..(tg.invertedY and "!" or "")..tg.flagY..")" end
    return disptxt
end
myballstrigger.fieldOrder = {
    "x","y",
    "width","height",
    "lerpStrengthX","lerpStrengthY",
    "positionModeX","positionModeY",
    "flagX","flagY",
    "invertedX","invertedY",
    "xOnly","yOnly",
}
myballstrigger.nodeLimits = {1, 1}
--[[
myballstrigger.placements = {
    na me = "a",
    data = {
        lerpStrengthX = 1.0,
        lerpStrengthY = 1.0,
        positionModeX = "NoEffect",
        positionModeY = "NoEffect",
        xOnly = false,
        yOnly = false,
        flagX = "",
        flagY = "",
        invertedX = false,
        invertedY = false,
    }
}
]]
myballstrigger.fieldInformation = {
    positionModeX = {
        options = enums.trigger_position_modes,
        editable = false
    },
    positionModeY = {
        options = enums.trigger_position_modes,
        editable = false
    }
}

return myballstrigger