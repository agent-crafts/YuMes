using Markdig;
using Ganss.Xss;
using YuMes.Application.Agents.Enums;
using YuMes.Domain.Services;
using YuMes.Agentic.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using YuMes.Application.Agents.Commands;
using YuMes.Application.Agents.Queries;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;
using YuMes.Web.Authentication;

namespace YuMes.Web.Controllers;

[Authorize(Policy = YuMesAuthentication.OwnerPolicy)]
[AutoValidateAntiforgeryToken]
[Route("studio/agents")]
public sealed class AgentsController(ListAgentsHandler listAgents, GetAgentHandler getAgent, IConfigService configService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken token) => View(await listAgents.HandleAsync(token));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Profile(Guid id, CancellationToken token)
    {
        var agent = await getAgent.HandleAsync(id, token);
        return agent is null ? NotFound() : View(agent);
    }

    [HttpGet("{id:guid}/playground")]
    public async Task<IActionResult> Playground(Guid id, CancellationToken token)
    {
        Response.Headers.CacheControl = "no-store";

        var agent = await getAgent.HandleAsync(id, token);

        return agent is null ? NotFound() : PartialView("_AgentPlayground", agent);
    }

    [HttpPost("{id:guid}/playground")]
    public async Task<IActionResult> RunPlayground([FromRoute] Guid id, [FromForm] string? prompt,
        [FromForm] List<AgentConversationTurn> history, [FromForm] Guid? conversationVersion,
        [FromServices] RunAgentPlaygroundHandler handler, CancellationToken token)
    {
        Response.Headers.CacheControl = "no-store";
        if (!ModelState.IsValid)
            return BadRequest(new { error = "Invalid request." });

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(90));

        try
        {
            var result = await handler.HandleAsync(id, prompt, history, conversationVersion, timeout.Token);

            return result.Status switch
            {
                PlaygroundResultStatus.Completed => Json(new { output = result.Output, html = RenderPlaygroundMarkdown(result.Output ?? string.Empty), activeVersionId = result.ActiveVersionId }),
                PlaygroundResultStatus.NotFound => NotFound(new { error = "Agent not found." }),
                PlaygroundResultStatus.Unavailable => Conflict(new { error = "The agent must be enabled and have a configured active version." }),
                PlaygroundResultStatus.VersionChanged => Conflict(new { error = "The active version changed. Start a new chat." }),
                _ => BadRequest(new { error = "Invalid prompt or conversation history. Start a new chat if the history limit was reached." })
            };
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested)
        {
            return StatusCode(504, new { error = "Execution timed out." });
        }
        catch (Exception exception) when (!token.IsCancellationRequested)
        {
            var logger = HttpContext.RequestServices.GetRequiredService<ILogger<AgentsController>>();
            var environment = HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>();
            var reference = HttpContext.TraceIdentifier;
            var stage = exception.Data["YuMes.ExecutionStage"] as string ?? "Application";
            var error = stage switch
            {
                "ToolResolution" => "Tool resolution failed. Check tool availability and MCP connectivity.",
                "ModelSetup" => "Model setup failed. Check model configuration.",
                "AgentExecution" => "Agent execution failed. Check model access and tool execution logs.",
                "ToolCleanup" => "Tool session cleanup failed.",
                _ => "Execution failed. Check application logs."
            };
            // Full exception details are restricted to development logs, never the HTTP response.
            if (environment.IsDevelopment())
                logger.LogError(exception, "Playground failed at {Stage} for agent {AgentId}. Reference: {Reference}", stage, id, reference);
            else
                logger.LogError("Playground failed at {Stage} for agent {AgentId}. Exception type: {ExceptionType}. Reference: {Reference}",
                    stage, id, exception.GetType().FullName, reference);
            return StatusCode(502, new { error = $"{error} Reference: {reference}", stage, reference });
        }
    }

    private static string RenderPlaygroundMarkdown(string markdown)
    {
        var pipeline = new MarkdownPipelineBuilder()
            .DisableHtml()
            .UsePipeTables()
            .UseAutoLinks()
            .Build();

        var sanitizer = new HtmlSanitizer();
        sanitizer.AllowedTags.Clear();

        foreach (var tag in new[] { "p", "br", "h1", "h2", "h3", "h4", "h5", "h6", "strong", "em", "del", "ul", "ol", "li", "blockquote", "pre", "code", "table", "thead", "tbody", "tr", "th", "td", "hr", "a" })
            sanitizer.AllowedTags.Add(tag);

        sanitizer.AllowedAttributes.Clear();
        sanitizer.AllowedAttributes.Add("href");
        sanitizer.AllowedAttributes.Add("class");

        return sanitizer.Sanitize(Markdown.ToHtml(markdown, pipeline));
    }

    [HttpGet("new")]
    public Task<IActionResult> Create(CancellationToken token) => ShowProfileAsync(new(), token);

    [HttpPost("new")]
    public async Task<IActionResult> Create([FromForm] AgentForm form, [FromServices] CreateAgentHandler handler, CancellationToken token)
    {
        if (!ModelState.IsValid) return await ShowProfileAsync(form, token);
        var result = await handler.HandleAsync(new(form.Name, form.Role!.Value, form.Description), token);
        return await ProfileResultAsync(result, form, "Agent added.", token);
    }

    [HttpGet("{id:guid}/edit")]
    public async Task<IActionResult> Edit(Guid id, CancellationToken token)
    {
        var agent = await getAgent.HandleAsync(id, token);
        if (agent is null) return NotFound();
        ViewData["AgentId"] = id;
        return await ShowProfileAsync(new AgentForm { Name = agent.Name, Role = agent.Role, Description = agent.Description }, token, agent);
    }

    [HttpPost("{id:guid}/edit")]
    public async Task<IActionResult> Edit([FromRoute] Guid id, [FromForm] AgentForm form,
        [FromServices] UpdateAgentHandler handler, CancellationToken token)
    {
        ViewData["AgentId"] = id;
        if (!ModelState.IsValid)
            return await getAgent.HandleAsync(id, token) is { } agent ? await ShowProfileAsync(form, token, agent) : NotFound();
        var result = await handler.HandleAsync(new(id, form.Name, form.Role!.Value, form.Description), token);
        return await ProfileResultAsync(result, form, "Agent updated.", token, id);
    }

    [HttpGet("{id:guid}/disable")]
    public Task<IActionResult> Disable(Guid id, CancellationToken token) => ShowConfirmationAsync(id, AgentConfirmationAction.Disable, token);

    [HttpGet("{id:guid}/enable")]
    public Task<IActionResult> Enable(Guid id, CancellationToken token) => ShowConfirmationAsync(id, AgentConfirmationAction.Enable, token);

    [HttpPost("{id:guid}/status")]
    public async Task<IActionResult> SetStatus([FromRoute] Guid id, [FromForm] AgentStatus? status, [FromForm] string? confirmationName,
        [FromServices] SetAgentStatusHandler handler, CancellationToken token)
    {
        if (!ModelState.IsValid || status is null || !Enum.IsDefined(status.Value)) return BadRequest();
        var result = await handler.HandleAsync(new(id, status.Value, confirmationName), token);
        if (result == AgentSaveResult.ConfirmationMismatch)
            return await ShowConfirmationAsync(id, status.Value == AgentStatus.Active ? AgentConfirmationAction.Enable : AgentConfirmationAction.Disable, token, true);
        if (result != AgentSaveResult.Saved) return Failure(result);
        TempData["AgentNotice"] = "Agent status updated.";
        return RedirectToAction(nameof(Profile), new { id });
    }

    [HttpGet("{id:guid}/versions")]
    public async Task<IActionResult> Versions(Guid id, CancellationToken token)
    {
        var agent = await getAgent.HandleAsync(id, token);
        return agent is null ? NotFound() : View(agent);
    }

    [HttpGet("{id:guid}/versions/new", Name = "AgentDraftNew")]
    [HttpGet("{id:guid}/versions/{versionId:guid}/edit", Name = "AgentDraftEdit")]
    public async Task<IActionResult> Draft([FromRoute] Guid id, [FromRoute] Guid? versionId,
        [FromQuery] Guid? sourceVersionId, CancellationToken token)
    {
        if (!ModelState.IsValid || (versionId.HasValue && sourceVersionId.HasValue)) return BadRequest();
        var agent = await getAgent.HandleAsync(id, token);
        if (agent is null) return NotFound();
        var selectedId = versionId ?? sourceVersionId;
        var version = selectedId.HasValue ? agent.Versions.SingleOrDefault(v => v.Id == selectedId) : null;
        if (selectedId.HasValue && version is null) return NotFound();
        if (versionId.HasValue && version?.Status != AgentVersionStatus.Draft) return Conflict();
        ViewData["AgentId"] = id;
        ViewData["VersionId"] = versionId;
        if (sourceVersionId.HasValue) SetDraftSource(version);
        var form = version is null ? new DraftForm { Model = configService.DefaultModel ?? string.Empty } : new DraftForm
        {
            Instructions = version.Instructions, Model = version.HasConfiguredModel ? version.Model : "", Temperature = version.Temperature
        };
        Response.Headers.Vary = "X-YuMes-Agent-Dialog";
        Response.Headers.CacheControl = "no-store";
        if (Request.Headers["X-YuMes-Agent-Dialog"] == "1") return PartialView("_DraftForm", form);
        return View(form);
    }

    [HttpPost("{id:guid}/versions/new")]
    [HttpPost("{id:guid}/versions/{versionId:guid}/edit")]
    public async Task<IActionResult> Draft([FromRoute] Guid id, [FromRoute] Guid? versionId, [FromForm] DraftForm form, [FromForm] Guid? sourceVersionId,
        [FromServices] AddAgentDraftHandler addDraft, [FromServices] UpdateAgentDraftHandler updateDraft, CancellationToken token)
    {
        if (!ModelState.IsValid)
        {
            var agent = await getAgent.HandleAsync(id, token);
            if (agent is null) return NotFound();
            if (versionId.HasValue)
            {
                var existing = agent.Versions.SingleOrDefault(v => v.Id == versionId);
                if (existing is null) return NotFound();
                if (existing.Status != AgentVersionStatus.Draft) return Conflict();
            }
            ViewData["AgentId"] = id;
            ViewData["VersionId"] = versionId;
            if (versionId is null && sourceVersionId.HasValue) SetDraftSource(agent.Versions.SingleOrDefault(v => v.Id == sourceVersionId));
            ViewData["OpenDraftForm"] = form;
            return View("Versions", agent);
        }
        var result = versionId is Guid version
            ? await updateDraft.HandleAsync(new(id, version, form.Instructions, form.Model, form.Temperature!.Value), token)
            : await addDraft.HandleAsync(new(id, form.Instructions, form.Model, form.Temperature!.Value), token);
        return VersionResult(result, id, "Draft saved.");
    }

    private void SetDraftSource(AgentVersionDetails? source)
    {
        if (source is null) return;
        ViewData["SourceVersionId"] = source.Id;
        ViewData["SourceVersionNumber"] = source.VersionNumber;
    }

    [HttpGet("{id:guid}/versions/{versionId:guid}/activate")]
    public Task<IActionResult> Activate(Guid id, Guid versionId, CancellationToken token) =>
        ShowConfirmationAsync(id, AgentConfirmationAction.Activate, token, versionId: versionId);

    [HttpPost("{id:guid}/versions/{versionId:guid}/activate"), ActionName(nameof(Activate))]
    public async Task<IActionResult> ConfirmActivation([FromRoute] Guid id, [FromRoute] Guid versionId, [FromForm] string? confirmationName,
        [FromServices] ActivateAgentVersionHandler handler, CancellationToken token)
    {
        var result = await handler.HandleAsync(new(id, versionId, confirmationName), token);
        return result == AgentSaveResult.ConfirmationMismatch
            ? await ShowConfirmationAsync(id, AgentConfirmationAction.Activate, token, mismatch: true, versionId: versionId)
            : VersionResult(result, id, "Version activated.");
    }

    [HttpGet("{id:guid}/delete")]
    public Task<IActionResult> Delete(Guid id, CancellationToken token) => ShowConfirmationAsync(id, AgentConfirmationAction.Delete, token);

    [HttpPost("{id:guid}/delete"), ActionName(nameof(Delete))]
    public async Task<IActionResult> ConfirmDelete([FromRoute] Guid id, [FromForm] string? confirmationName,
        [FromServices] DeleteAgentHandler handler, CancellationToken token)
    {
        var result = await handler.HandleAsync(new(id, confirmationName), token);
        return result == AgentSaveResult.ConfirmationMismatch ? await ShowConfirmationAsync(id, AgentConfirmationAction.Delete, token, true)
            : await ProfileResultAsync(result, null, "Agent deleted.", token);
    }

    private async Task<IActionResult> ShowConfirmationAsync(Guid id, AgentConfirmationAction action, CancellationToken token, bool mismatch = false, Guid? versionId = null)
    {
        var agent = await getAgent.HandleAsync(id, token);
        if (agent is null) return NotFound();
        AgentVersionDetails? version = null;
        if (action == AgentConfirmationAction.Activate)
        {
            version = agent.Versions.SingleOrDefault(v => v.Id == versionId);
            if (version is null) return NotFound();
            if (!version.CanActivate) return Failure(AgentSaveResult.InvalidTransition);
        }
        Response.Headers.Vary = "X-YuMes-Agent-Dialog";
        Response.Headers.CacheControl = "no-store";
        var model = new AgentConfirmationViewModel(agent, action, mismatch, version);
        if (mismatch) Response.StatusCode = StatusCodes.Status400BadRequest;
        return Request.Headers["X-YuMes-Agent-Dialog"] == "1" ? PartialView("_AgentConfirmation", model) : View("ConfirmAction", model);
    }

    private async Task<IActionResult> ShowProfileAsync(AgentForm form, CancellationToken token, AgentDetails? agent = null)
    {
        Response.Headers.Vary = "X-YuMes-Agent-Dialog";
        Response.Headers.CacheControl = "no-store";
        if (Request.Headers["X-YuMes-Agent-Dialog"] == "1") return PartialView("_ProfileForm", form);
        ViewData["OpenAgentForm"] = form;
        return agent is null ? View("Index", await listAgents.HandleAsync(token)) : View("Profile", agent);
    }

    private async Task<IActionResult> ProfileResultAsync(AgentSaveResult result, AgentForm? form, string notice, CancellationToken token, Guid? id = null)
    {
        if (result == AgentSaveResult.Saved)
        {
            TempData["AgentNotice"] = notice;
            return id.HasValue ? RedirectToAction(nameof(Profile), new { id }) : RedirectToAction(nameof(Index));
        }
        if (result == AgentSaveResult.DuplicateName && form is not null)
        {
            ModelState.AddModelError(nameof(form.Name), "An agent with this name already exists.");
            if (id is Guid agentId)
                return await getAgent.HandleAsync(agentId, token) is { } agent ? await ShowProfileAsync(form, token, agent) : NotFound();
            return await ShowProfileAsync(form, token);
        }
        return Failure(result);
    }

    private IActionResult VersionResult(AgentSaveResult result, Guid id, string notice)
    {
        if (result != AgentSaveResult.Saved) return Failure(result);
        TempData["AgentNotice"] = notice;
        return RedirectToAction(nameof(Versions), new { id });
    }

    private IActionResult Failure(AgentSaveResult result) => result switch
    {
        AgentSaveResult.NotFound => NotFound(),
        AgentSaveResult.InvalidTransition => Conflict("Only configured drafts and archived versions can be activated on an enabled agent. Published versions cannot be edited."),
        _ => Conflict("This agent changed since it was loaded. Reload and try again.")
    };
}