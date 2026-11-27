local script = {
    name = "FlagifyCameraTrigger",
    displayName = "Flagify Camera Trigger",
    parameters = {
        id = "0",
        awesomeMode = false,
        --flagtoggled = true,
    },
    fieldOrder = {"id", "awesomeMode"},
    tooltip = "Converts a camera trigger into its corresponding Maddie's Helping Hand Flag-Toggled variant (or Ambrosia Helper, if it's Advance Target), keeping the same settings.\nIf the trigger is already flag-toggled, this converts it back to a vanilla trigger.\nCurrently supports offsets, smooth offsets, targets, advance targets, and catchup speed triggers.",
    tooltips = {
        id = "The entity ID of the trigger to convert.",
        awesomeMode = "This makes your flag names AWESOME. Only does anything when flagifying a trigger and not when deflagifying it.",
        --flagtoggled = "",
    },
}

local function generate_awesome_flag_name()
    local stuff1 = {
        "",
        "Flag",
        "Cool",
        "Awesome",
        "SuperAwesome",
        "SuperDuperAwesome",
        "MyFluffyFlag",
        "Fluffy",
        "Weird",
        "Gay",
        "Flagster",
        "FlagUsedForAdvanceCameraTargetPurposes",
        "YouCantGetThisFlagFromAnyOtherTrigger",
        "ItsLiterallyCutes",
        "Camera",
    }
    local stuff2 = {
        "",
        "Yay",
        "Yum",
        "Nom",
        "Wow",
        "Augh",
        "Meow",
        "Mrow",
        "Woof",
        "Squeak",
        "Growl",
        "Awa",
        "Grr",
    }
    ::reroll::
    local part1 = stuff1[math.random(#stuff1)]
    local flag = math.random()>=0.5 and "Flag" or ""
    local part2 = stuff2[math.random(#stuff2)]
    if part1..flag..part2 == "" then goto reroll end
    local reptxt
    local replimit
    if part2 == "Awa" or part2 == "Grr" then
        reptxt = part2 == "Awa" and "wa" or "r"
        replimit = 8
    else
        reptxt = part2
        replimit = 3
    end
    for rep=0,math.random(0,replimit),1 do
        part2 = part2..reptxt
    end
    return part1..flag..part2
end

local function getflag(args)
    return args.awesomeMode and generate_awesome_flag_name() or "camera"..args.id
end

local normalTriggers = {
    "cameraOffsetTrigger",
    "everest/smoothCameraOffsetTrigger",
    "cameraTargetTrigger",
    "cameraAdvanceTargetTrigger",
    "MaxHelpingHand/CameraCatchupSpeedTrigger",
}

local flagToggledTriggers = {
    "MaxHelpingHand/FlagToggleCameraOffsetTrigger",
    "MaxHelpingHand/FlagToggleSmoothCameraOffsetTrigger",
    "MaxHelpingHand/FlagToggleCameraTargetTrigger",
    "AmbrosiaHelper/FlagToggleAdvanceCameraTargetTrigger",
    "MaxHelpingHand/FlagToggleCameraCatchupSpeedTrigger",
}

function script.run(room, args)
    for _, tg in ipairs(room.triggers) do
        -- maybe i'll refactor this a third time to just envelop the for loops in the if, instead of using a goto to emulate a continue
        if tg._id ~= tonumber(args.id) then goto continue end

        for k, v in ipairs(normalTriggers) do
            if tg._name == v then
                tg.flag = getflag(args)
                tg.inverted = true
                tg._name = flagToggledTriggers[k]
                return
            end
        end
        for k, v in ipairs(flagToggledTriggers) do
            if tg._name == v then
                tg.flag = nil
                tg.inverted = nil
                tg._name = normalTriggers[k]
                return
            end
        end
        
        ::continue::
    end
end

return script

-- old algorithm
--[[
-- treating advanced targets and my trigger separately because i'm awesome
if tg._name == "cameraAdvanceTargetTrigger" then
    tg.flag = getflag(args)
    tg.inverted = true
    tg._name = "AmbrosiaHelper/FlagToggleAdvanceCameraTargetTrigger"
    break
elseif tg._name == "AmbrosiaHelper/FlagToggleAdvanceCameraTargetTrigger" then
    tg.flag = nil
    tg.inverted = nil
    tg._name = "cameraAdvanceTargetTrigger"
    break
end

-- figure out if u want to change this code formating thing
local isFlagToggledAlready = string.find(tg._name, "FlagToggle")
if isFlagToggledAlready then
    tg.flag = nil
    tg.inverted = nil
    tg._name = string.gsub(tg._name, "MaxHelpingHand/FlagToggleC", "c")
    break
else
    tg.flag = getflag(args)
    tg.inverted = true
    tg._name = string.gsub(tg._name, "c", "MaxHelpingHand/FlagToggleC")
    break
end
]]