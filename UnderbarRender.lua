-- Underbar Studio 8. Start from Resolve > Workspace > Scripts during a render.
-- Reads the current project job list. Never changes the project or queue.
local app = Resolve()
local pm = app and app:GetProjectManager()
local project = pm and pm:GetCurrentProject()
local file = os.getenv("LOCALAPPDATA") .. "\\Underbar\\resolve.txt"
local function send(progress)
    local stream = io.open(file, "w")
    if stream then stream:write(tostring(progress)) stream:close() end
end
if not project or not project:IsRenderingInProgress() then
    print("Start a render first, then run UnderbarRender.")
    return
end
local current = nil
while project:IsRenderingInProgress() do
    for _,job in ipairs(project:GetRenderJobList() or {}) do
        local status = project:GetRenderJobStatus(job.JobId)
        if status and status.JobStatus == "Rendering" then
            local percent = tonumber(status.CompletionPercentage)
            current = job.JobId
            if percent then send(math.min(99,math.floor(percent))) end
        end
    end
    if bmd and bmd.wait then bmd.wait(1) else
        print("The installed scripting runtime lacks bmd.wait. One sample published.")
        return
    end
end
local last = current and project:GetRenderJobStatus(current)
if last and (last.JobStatus == "Complete" or last.JobStatus == "Completed") then
    send(100)
end
