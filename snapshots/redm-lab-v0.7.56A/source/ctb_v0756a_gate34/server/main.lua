local RESOURCE = GetCurrentResourceName()

local function log(msg)
    print(('[CTB56A-SERVER] %s'):format(msg))
end

RegisterNetEvent('ctb_v0756a_gate34:submit', function(result)
    local src = source
    if type(result) ~= 'table' then
        log(('rejected non-table result from %s'):format(src))
        return
    end

    result.ServerReceivedAt = os.date('!%Y-%m-%dT%H:%M:%SZ')
    result.SourcePlayer = src

    local stamp = os.date('!%Y%m%d-%H%M%S')
    local cls = tostring(result.Classification or 'UNKNOWN'):gsub('[^%w_-]', '_')
    local path = ('results/v0756a-gate34-%s-%s.json'):format(stamp, cls)
    local encoded = json.encode(result)

    local ok, saved = pcall(SaveResourceFile, RESOURCE, path, encoded, #encoded)
    local pass = ok and saved ~= false
    if pass then
        log(('saved %s classification=%s'):format(path, tostring(result.Classification)))
        if result.Summary then
            log(('summary valid=%s winner=%s repeat=%s unrelated=%s reload=%s local=%s'):format(
                tostring(result.Summary.ValidTrials),
                tostring(result.Summary.ExpectedWinner),
                tostring(result.Summary.PerBoneRepeatAgreement),
                tostring(result.Summary.UnrelatedNoiseGate),
                tostring(result.Summary.ReloadGate),
                tostring(result.Summary.LocalTransformGate)))
        end
    else
        log(('FAILED to save result: %s'):format(tostring(saved)))
    end

    TriggerClientEvent('ctb_v0756a_gate34:saved', src, path, pass)
end)
