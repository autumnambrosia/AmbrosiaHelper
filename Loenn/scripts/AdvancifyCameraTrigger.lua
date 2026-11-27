local script = {
    name = "AdvancifyCameraTrigger",
    displayName = "Advancify Camera Trigger",
    parameters = {
        id = "0",
    },
    --fieldOrder = {"id", "awesomeMode"},
    tooltip = "Evolves a Camera Target trigger into an Advance Camera Target, keeping the same settings.\nIf the trigger is already advanced, this converts it back to a normal target. Camera offsets evolve into smooth camera offsets.",
    tooltips = {
        id = "The entity ID of the trigger to convert.",
    },
}

local normalTriggers = {
    "cameraOffsetTrigger",
    "MaxHelpingHand/FlagToggleCameraOffsetTrigger",
    "cameraTargetTrigger",
    "MaxHelpingHand/FlagToggleCameraTargetTrigger",
}

local advanceTriggers = {
    "everest/smoothCameraOffsetTrigger",
    "MaxHelpingHand/FlagToggleSmoothCameraOffsetTrigger",
    "cameraAdvanceTargetTrigger",
    "AmbrosiaHelper/FlagToggleAdvanceCameraTargetTrigger",
}

function script.run(room, args)
    for _, tg in ipairs(room.triggers) do
        -- maybe i'll refactor this a third time to just envelop the for loops in the if, instead of using a goto to emulate a continue
        if tg._id ~= tonumber(args.id) then goto continue end
        local isOffset = string.find(tg._name, "Offset")
        
        for k, v in ipairs(normalTriggers) do
            if tg._name == v then
                tg._name = advanceTriggers[k]
                if isOffset then
                    -- camera offset -> smooth camera offset
                    tg.offsetXFrom = tg.cameraX
                    tg.offsetXTo = tg.cameraX
                    tg.offsetYFrom = tg.cameraY
                    tg.offsetYTo = tg.cameraY
                    tg.xOnly, tg.yOnly = false, false
                    tg.positionMode = "NoEffect"
                    tg.cameraX, tg.cameraY = nil, nil
                else
                    -- camera target -> advance camera target
                    tg.lerpStrengthX, tg.lerpStrengthY = tg.lerpStrength, tg.lerpStrength
                    tg.positionModeX, tg.positionModeY = tg.positionMode, tg.positionMode
                    tg.deleteFlag = nil
                    tg.lerpStrength, tg.positionMode = nil, nil
                    -- for flag-toggled camera advance targets
                    if tg._name == "AmbrosiaHelper/FlagToggleAdvanceCameraTargetTrigger" then
                        tg.flagX = tg.flag
                        tg.flagY = tg.flag
                        tg.invertedX = tg.inverted
                        tg.invertedY = tg.inverted
                        tg.flag, tg.inverted = nil, nil
                    end
                end
                return
            end
        end
        for k, v in ipairs(advanceTriggers) do
            if tg._name == v then
                tg._name = normalTriggers[k]
                if isOffset then
                    -- smooth camera offset -> camera offset
                    tg.cameraX = tg.offsetXTo
                    tg.cameraY = tg.offsetYTo
                    tg.xOnly, tg.yOnly = nil, nil
                    tg.positionMode = nil
                    tg.offsetXFrom, tg.offsetXTo = nil, nil
                    tg.offsetYFrom, tg.offsetYTo = nil, nil
                else
                    -- advance camera target -> camera target
                    tg.deleteFlag = ""
                    tg.lerpStrength = (tg.lerpStrengthX + tg.lerpStrengthY) / 2
                    tg.positionMode = tg.positionModeX -- not really sure of a good way to do this
                    tg.lerpStrengthX, tg.lerpStrengthY = nil, nil
                    tg.positionModeX, tg.positionModeY = nil, nil
                    -- for flag-toggled camera advance targets
                    if tg._name == "MaxHelpingHand/FlagToggleCameraTargetTrigger" then
                        tg.flag = tg.flagX
                        tg.inverted = tg.invertedX
                        tg.flagX, tg.flagY = nil, nil
                        tg.invertedX, tg.invertedY = nil, nil
                    end
                end
                return
            end
        end
        
        ::continue::
    end
end

return script