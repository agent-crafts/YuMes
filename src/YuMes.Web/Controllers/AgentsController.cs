using Mediator;
using YuMes.Application.Disciplines.Queries;
using Microsoft.AspNetCore.Mvc.Rendering;
using Markdig;
using Ganss.Xss;
using YuMes.Application.Agents.Enums;
using YuMes.Agentic.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using YuMes.Application.Agents.Commands;
using YuMes.Application.Conversations.Commands;
using YuMes.Application.Conversations.Enums;
using YuMes.Application.Conversations.Queries;
using YuMes.Application.Tools.Commands;
using YuMes.Application.Agents.Queries;
using YuMes.Application.ProjectAgents.Commands;
using YuMes.Application.ProjectAgents.Queries;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;
using YuMes.Web.Authentication;

namespace YuMes.Web.Controllers;

[Authorize(Policy = YuMesAuthentication.ProjectManagementPolicy)]
[AutoValidateAntiforgeryToken]
[Route("studio/agents")]
public sealed class AgentsController(ISender sender) : Controller
{
    private bool IsOwner => User.IsInRole(nameof(UserRole.Owner));

    private async Task<Project?> GetScopeAsync(CancellationToken token) =>
        await sender.Send(new GetProjectAgentScopeQuery(null, IsOwner), token);

    private bool RequiresProjectVersions(bool projectVersions) => !IsOwner || projectVersions;

    private bool IsProjectProfile => RequiresProjectVersions(
        bool.TryParse(Request.Query["projectVersions"], out var projectVersions) && projectVersions);

    private async Task<Project?> GetVersionProjectAsync(bool projectVersions, CancellationToken token)
    {
        return RequiresProjectVersions(projectVersions) ? await GetScopeAsync(token) : null;
    }

    private async Task<AgentDetails?> GetVersionScopeAsync(
        Guid id,
        bool projectVersions,
        CancellationToken token)
    {
        if (!RequiresProjectVersions(projectVersions))
        {
            return await sender.Send(new GetAgentQuery(id, CatalogOnly: true), token);
        }

        var project = await GetScopeAsync(token);
        return project is null ? null : await sender.Send(new GetProjectAgentVersionsQuery(project.Id, id), token);
    }

    private async Task<AgentDetails?> GetProfileScopeAsync(Guid id, CancellationToken token)
    {
        var project = await GetScopeAsync(token);

        if (project is not null)
        {
            return await sender.Send(new GetProjectAgentVersionsQuery(project.Id, id), token);
        }

        return IsOwner ? await sender.Send(new GetAgentQuery(id, CatalogOnly: true), token) : null;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken token)
    {
        var project = await GetScopeAsync(token);

        if (!IsOwner && project is null)
        {
            return NotFound();
        }

        ViewData["AgentProject"] = project;

        if (project is not null)
        {
            var summaries = await sender.Send(new YuMes.Application.ProjectAgents.Queries.ListProjectAgentsQuery(project.Id, IsOwner), token);

            if (summaries is null)
            {
                return NotFound();
            }
            ViewData["ProjectAgentToolCounts"] = summaries.ToDictionary(a => a.Id, a => a.ActiveToolCount);
        }

        return View(await sender.Send(new ListAgentsQuery(), token));
    }

    [HttpGet("{id:guid}")]
    public Task<IActionResult> Profile(Guid id, CancellationToken token) =>
        ShowAgentProfileAsync(id, IsProjectProfile, token);

    private async Task<IActionResult> ShowAgentProfileAsync(
        Guid id,
        bool projectVersions,
        CancellationToken token)
    {
        var agent = await GetProfileScopeAsync(id, token);

        if (agent is null || (projectVersions && agent.ProjectId is null))
        {
            return NotFound();
        }

        if (!projectVersions && agent.ProjectId.HasValue)
        {
            var catalog = await sender.Send(new GetAgentQuery(id, IncludeVersions: false, CatalogOnly: true), token);

            if (catalog is null)
            {
                return NotFound();
            }

            agent = agent with { ActiveVersion = catalog.ActiveVersion };
        }

        ViewData["ProjectVersions"] = projectVersions;
        ViewData["AgentTools"] = await sender.Send(new GetAgentToolsQuery(id, agent.ProjectId), token);

        if (IsOwner)
        {
            ViewData["AgentToolAssignmentCatalog"] = await sender.Send(
                new GetAgentToolAssignmentCatalogQuery(id, agent.ProjectId), token);
        }

        return View("Profile", agent);
    }

    [HttpPost("{id:guid}/tools/{toolId:guid}/status")]
    public async Task<IActionResult> SetToolStatus(Guid id, Guid toolId, [FromForm] Guid projectId,
        [FromForm] ToolManagementAction operation, [FromForm] string? confirmationName, CancellationToken token)
    {
        if (!ModelState.IsValid || operation is not (ToolManagementAction.Enable or ToolManagementAction.Disable))
        {
            return BadRequest();
        }

        var project = await GetScopeAsync(token);

        if (project is null || project.Id != projectId)
        {
            return Conflict("Select the original project and retry.");
        }

        var assigned = await sender.Send(new GetAgentToolsQuery(id, projectId), token);

        if (!assigned.Any(tool => tool.Id == toolId))
        {
            return NotFound();
        }

        var result = await sender.Send(new YuMes.Application.ProjectTools.Commands.SetProjectToolStatusCommand(projectId, toolId, operation, confirmationName, IsOwner), token);

        if (result == ToolManagementResult.Forbidden)
        {
            return Forbid();
        }

        TempData["AgentNoticeError"] = result != ToolManagementResult.Saved;
        TempData["AgentNotice"] = result switch
        {
            ToolManagementResult.Saved => operation == ToolManagementAction.Enable ? "Tool enabled for this project." : "Tool disabled for this project.",
            ToolManagementResult.ConfirmationMismatch => "The name must match the tool’s current display name exactly.",
            _ => "Tool availability could not be updated. Check the integration and retry."
        };
        return RedirectToAction(nameof(Profile), new { id, tab = "tools", projectVersions = IsProjectProfile });
    }

    [Authorize(Policy = YuMesAuthentication.OwnerPolicy)]
    [HttpPost("{id:guid}/tools/assign")]
    public async Task<IActionResult> AssignTools(Guid id, [FromForm] Guid[] toolIds, CancellationToken token)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest();
        }

        var result = await sender.Send(new AssignAgentToolsCommand(id, toolIds ?? []), token);

        if (result == SetToolPermissionsResult.NotFound)
        {
            return NotFound();
        }

        TempData["AgentNoticeError"] = result != SetToolPermissionsResult.Saved;
        TempData["AgentNotice"] = result switch
        {
            SetToolPermissionsResult.Saved => "Tool assignments saved.",
            SetToolPermissionsResult.Invalid => "Select valid registered tools.",
            _ => "Assignments changed concurrently. Reload and retry."
        };
        return RedirectToAction(nameof(Profile), new { id, tab = "tools", projectVersions = IsProjectProfile });
    }

    [Authorize(Policy = YuMesAuthentication.OwnerPolicy)]
    [HttpPost("{id:guid}/tools/{toolId:guid}/remove")]
    public async Task<IActionResult> RemoveTool(
        Guid id,
        Guid toolId,
        [FromForm] string? confirmationName,
        CancellationToken token)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest();
        }

        if (await sender.Send(new GetAgentQuery(id), token) is null)
        {
            return NotFound();
        }

        var result = await sender.Send(new RemoveToolAgentCommand(toolId, id, confirmationName), token);

        if (result == SetToolPermissionsResult.NotFound)
        {
            return NotFound();
        }

        TempData["AgentNoticeError"] = result != SetToolPermissionsResult.Saved;
        TempData["AgentNotice"] = result switch
        {
            SetToolPermissionsResult.Saved => "Tool assignment removed.",
            SetToolPermissionsResult.Invalid => "The name must match the tool’s current display name exactly.",
            _ => "Assignments changed concurrently. Reload and retry."
        };
        return RedirectToAction(nameof(Profile), new { id, tab = "tools", projectVersions = IsProjectProfile });
    }

    [HttpGet("{id:guid}/playground")]
    public async Task<IActionResult> Playground(Guid id, CancellationToken token)
    {
        Response.Headers.CacheControl = "no-store";

        if (await GetScopeAsync(token) is null)
        {
            return NotFound();
        }

        var agent = await GetProfileScopeAsync(id, token);

        return agent is null ? NotFound() : PartialView("_AgentPlayground", agent);
    }

    [HttpGet("{id:guid}/versions/{versionId:guid}/playground")]
    public async Task<IActionResult> TestDraft(Guid id, Guid versionId, CancellationToken token)
    {
        Response.Headers.CacheControl = "no-store";

        if (await GetScopeAsync(token) is null)
        {
            return NotFound();
        }

        var agent = await GetProfileScopeAsync(id, token);

        if (agent is null)
        {
            return NotFound();
        }

        var version = agent.Versions.SingleOrDefault(item => item.Id == versionId);

        if (version is null)
        {
            return NotFound();
        }

        if (version.Status != AgentVersionStatus.Draft)
        {
            return Conflict();
        }

        ViewData["PlaygroundVersionId"] = version.Id;
        return PartialView("_AgentPlayground", agent);
    }

    [HttpPost("{id:guid}/playground")]
    public async Task<IActionResult> RunPlayground([FromRoute] Guid id, [FromForm] string? prompt,
        [FromForm] List<AgentConversationTurn> history, [FromForm] Guid? conversationVersion, [FromForm] Guid? projectId,
        [FromForm] Guid? selectedVersionId,
        CancellationToken token)
    {
        Response.Headers.CacheControl = "no-store";

        if (!ModelState.IsValid)
        {
            return BadRequest(new { error = "Invalid request." });
        }

        var project = await GetScopeAsync(token);

        if (project is null || project.Id != projectId)
        {
            return Conflict(new { error = "The selected project changed. Reopen Playground and start a new chat." });
        }

        if (selectedVersionId is null)
        {
            return BadRequest(new { error = "Published agents run through saved conversations. Reopen Playground." });
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(90));

        try
        {
            var result = await sender.Send(new RunAgentPlaygroundCommand(id, prompt, history, conversationVersion, selectedVersionId, IsOwner), timeout.Token);

            return result.Status switch
            {
                PlaygroundResultStatus.Completed => Json(new { output = result.Output, html = RenderPlaygroundMarkdown(result.Output ?? string.Empty), activeVersionId = result.ActiveVersionId }),
                PlaygroundResultStatus.NotFound => NotFound(new { error = "Agent not found." }),
                PlaygroundResultStatus.Unavailable => Conflict(new { error = "The agent must be enabled in the selected project and have a configured active version or selected draft." }),
                PlaygroundResultStatus.VersionChanged => Conflict(new { error = "The selected version changed. Start a new chat." }),
                _ => BadRequest(new { error = "Invalid prompt or conversation history. Start a new chat if the history limit was reached." })
            };
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested)
        {
            return StatusCode(504, new { error = "Execution timed out." });
        }
        catch (Exception exception) when (!token.IsCancellationRequested)
        {
            return PlaygroundFailure(exception, id);
        }
    }

    private IActionResult PlaygroundFailure(Exception exception, Guid agentId)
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
        {
            logger.LogError(exception, "Playground failed at {Stage} for agent {AgentId}. Reference: {Reference}", stage, agentId, reference);
        }
        else
        {
            logger.LogError("Playground failed at {Stage} for agent {AgentId}. Exception type: {ExceptionType}. Reference: {Reference}",
                stage, agentId, exception.GetType().FullName, reference);
        }
        return StatusCode(502, new { error = $"{error} Reference: {reference}", stage, reference });
    }

    [HttpGet("{id:guid}/playground/conversations")]
    public async Task<IActionResult> ListPlaygroundConversations(Guid id, CancellationToken token)
    {
        Response.Headers.CacheControl = "no-store";
        var result = await sender.Send(new ListConversationsQuery(id, 0, ListConversationsQuery.MaxPageSize), token);

        return result.Status == ConversationStatus.Succeeded
            ? Json(result.Items.Select(item => new
            {
                id = item.Id,
                versionId = item.ProjectAgentVersionId,
                versionNumber = result.Versions?.GetValueOrDefault(item.ProjectAgentVersionId)?.Number,
                model = result.Versions?.GetValueOrDefault(item.ProjectAgentVersionId)?.Model,
                messageCount = item.MessageCount,
                createdAtUtc = item.CreatedAtUtc,
                firstMessagePreview = item.FirstMessagePreview
            }))
            : NotFound(new { error = "Conversations are not available." });
    }

    [HttpPost("{id:guid}/playground/conversations")]
    public async Task<IActionResult> StartPlaygroundConversation(
        Guid id,
        [FromForm] Guid? projectId,
        CancellationToken token)
    {
        Response.Headers.CacheControl = "no-store";

        if (!await IsCurrentProjectAsync(projectId, token))
        {
            return Conflict(new { error = ProjectChangedMessage });
        }

        var result = await sender.Send(new CreateConversationCommand(id), token);

        return result.Status switch
        {
            ConversationStatus.Succeeded => Json(new
            {
                conversationId = result.ConversationId,
                versionId = result.ProjectAgentVersionId
            }),
            ConversationStatus.NotFound => NotFound(new { error = "Agent not found." }),
            _ => Conflict(new { error = "The agent must be enabled in the selected project and have a configured active version." })
        };
    }

    // Upgrading never edits the source conversation: it starts a new one on the latest active version.
    [HttpPost("{id:guid}/playground/conversations/{conversationId:guid}/upgrade")]
    public async Task<IActionResult> UpgradePlaygroundConversation(
        Guid id,
        Guid conversationId,
        [FromForm] Guid? projectId,
        CancellationToken token)
    {
        Response.Headers.CacheControl = "no-store";

        if (!await IsCurrentProjectAsync(projectId, token))
        {
            return Conflict(new { error = ProjectChangedMessage });
        }

        var result = await sender.Send(new UpgradeConversationCommand(id, conversationId), token);

        return result.Status switch
        {
            ConversationStatus.Succeeded => Json(new
            {
                conversationId = result.ConversationId,
                versionId = result.ProjectAgentVersionId,
                versionNumber = result.VersionNumber,
                model = result.Model
            }),
            ConversationStatus.NotFound => NotFound(new { error = "Conversation not found." }),
            ConversationStatus.UpToDate => Conflict(new { error = "This conversation already uses the latest version." }),
            _ => Conflict(new { error = "The conversation could not be upgraded. Reopen Playground and try again." })
        };
    }

    [HttpGet("{id:guid}/playground/conversations/{conversationId:guid}")]
    public async Task<IActionResult> GetPlaygroundConversation(
        Guid id,
        Guid conversationId,
        [FromQuery] int? before,
        CancellationToken token)
    {
        Response.Headers.CacheControl = "no-store";

        if (before is < 1)
        {
            return BadRequest(new { error = "The 'before' cursor must be a positive message sequence." });
        }

        var result = await sender.Send(new GetConversationQuery(id, conversationId, before), token);

        if (result.Conversation is null)
        {
            return NotFound(new { error = "Conversation not found." });
        }

        return Json(new
        {
            id = result.Conversation.Id,
            versionId = result.Conversation.ProjectAgentVersionId,
            versionNumber = result.Conversation.Version.Number,
            model = result.Conversation.Version.Model,
            newerVersion = result.Conversation.NewerVersion is null ? null : new
            {
                number = result.Conversation.NewerVersion.Number,
                model = result.Conversation.NewerVersion.Model
            },
            hasOlderMessages = result.Conversation.HasOlderMessages,
            messages = result.Conversation.Messages.Select(message => new
            {
                sequence = message.Sequence,
                role = message.Role.ToString().ToLowerInvariant(),
                content = message.Content,
                html = message.Role == ConversationMessageRole.Assistant
                    ? RenderPlaygroundMarkdown(message.Content)
                    : null
            })
        });
    }

    [HttpPost("{id:guid}/playground/conversations/{conversationId:guid}/turns")]
    public async Task<IActionResult> RunPlaygroundConversationTurn(
        Guid id,
        Guid conversationId,
        [FromForm] string? prompt,
        [FromForm] Guid? projectId,
        CancellationToken token)
    {
        Response.Headers.CacheControl = "no-store";

        if (!ModelState.IsValid)
        {
            return BadRequest(new { error = "Invalid request." });
        }

        if (!await IsCurrentProjectAsync(projectId, token))
        {
            return Conflict(new { error = ProjectChangedMessage });
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(RunConversationTurnHandler.ExecutionDeadline);

        try
        {
            var result = await sender.Send(new RunConversationTurnCommand(id, conversationId, prompt), timeout.Token);

            return result.Status switch
            {
                ConversationStatus.Succeeded => Json(new
                {
                    output = result.Output,
                    html = RenderPlaygroundMarkdown(result.Output ?? string.Empty),
                    activeVersionId = result.ProjectAgentVersionId
                }),
                ConversationStatus.NotFound => NotFound(new { error = "Conversation not found." }),
                ConversationStatus.Busy => Conflict(new { error = "A response is still being generated for this conversation. Wait for it to finish." }),
                ConversationStatus.Conflict => Conflict(new { error = "The conversation changed while the response was generated. Nothing was saved. Reload it and try again." }),
                ConversationStatus.Unavailable => Conflict(new { error = "The agent version for this conversation is not available." }),
                ConversationStatus.InvalidResponse => StatusCode(502, new { error = "The agent returned no usable response. Nothing was saved." }),
                _ => BadRequest(new { error = "Invalid prompt." })
            };
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested)
        {
            return StatusCode(504, new { error = "Execution timed out. Nothing was saved." });
        }
        catch (Exception exception) when (!token.IsCancellationRequested)
        {
            return PlaygroundFailure(exception, id);
        }
    }

    private const string ProjectChangedMessage = "The selected project changed. Reopen Playground and start a new chat.";

    private async Task<bool> IsCurrentProjectAsync(Guid? projectId, CancellationToken token)
    {
        var project = await GetScopeAsync(token);
        return project is not null && project.Id == projectId;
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
        {
                sanitizer.AllowedTags.Add(tag);
        }

        sanitizer.AllowedAttributes.Clear();
        sanitizer.AllowedAttributes.Add("href");
        sanitizer.AllowedAttributes.Add("class");

        return sanitizer.Sanitize(Markdown.ToHtml(markdown, pipeline));
    }

    [Authorize(Policy = YuMesAuthentication.OwnerPolicy)]
    [HttpGet("new")]
    public Task<IActionResult> Create(CancellationToken token) => ShowProfileAsync(new(), token);

    [Authorize(Policy = YuMesAuthentication.OwnerPolicy)]
    [HttpPost("new")]
    public async Task<IActionResult> Create([FromForm] AgentForm form, CancellationToken token)
    {
        if (!ModelState.IsValid)
        {
            return await ShowProfileAsync(form, token);
        }

        var result = await sender.Send(new CreateAgentCommand(form.Name, form.Description, form.DisciplineId!.Value), token);
        return await ProfileResultAsync(result, form, "Agent added.", token);
    }

    [Authorize(Policy = YuMesAuthentication.OwnerPolicy)]
    [HttpGet("{id:guid}/edit")]
    public async Task<IActionResult> Edit(Guid id, CancellationToken token)
    {
        var agent = await sender.Send(new GetAgentQuery(id), token);

        if (agent is null)
        {
            return NotFound();
        }

        ViewData["AgentId"] = id;
        return await ShowProfileAsync(new AgentForm { Name = agent.Name, Description = agent.Description, DisciplineId = agent.DisciplineId }, token, agent);
    }

    [Authorize(Policy = YuMesAuthentication.OwnerPolicy)]
    [HttpPost("{id:guid}/edit")]
    public async Task<IActionResult> Edit(
        [FromRoute] Guid id,
        [FromForm] AgentForm form,
        CancellationToken token)
    {
        ViewData["AgentId"] = id;

        if (!ModelState.IsValid)
        {
            return await sender.Send(new GetAgentQuery(id), token) is { } agent ? await ShowProfileAsync(form, token, agent) : NotFound();
        }

        var result = await sender.Send(new UpdateAgentCommand(id, form.Name, form.Description, form.DisciplineId!.Value), token);
        return await ProfileResultAsync(result, form, "Agent updated.", token, id);
    }

    [HttpGet("{id:guid}/disable")]
    public Task<IActionResult> Disable(
        Guid id,
        CancellationToken token) => ShowConfirmationAsync(id, AgentConfirmationAction.Disable, token);

    [HttpGet("{id:guid}/enable")]
    public Task<IActionResult> Enable(
        Guid id,
        CancellationToken token) => ShowConfirmationAsync(id, AgentConfirmationAction.Enable, token);

    [HttpPost("{id:guid}/status")]
    public async Task<IActionResult> SetStatus(
        [FromRoute] Guid id,
        [FromForm] AgentStatus? status,
        [FromForm] string? confirmationName,
        [FromForm] Guid? projectId,
        CancellationToken token)
    {
        if (!ModelState.IsValid || status is null || !Enum.IsDefined(status.Value))
        {
            return BadRequest();
        }

        var project = await GetScopeAsync(token);

        if (project is null || project.Id != projectId)
        {
            return Conflict("Select the original project and retry.");
        }

        var result = await sender.Send(new SetProjectAgentStatusCommand(project.Id, id, status.Value, confirmationName, IsOwner), token);

        if (result == AgentSaveResult.ConfirmationMismatch)
        {
            return await ShowConfirmationAsync(id, status.Value == AgentStatus.Active ? AgentConfirmationAction.Enable : AgentConfirmationAction.Disable, token, true);
        }

        if (result != AgentSaveResult.Saved)
        {
            return Failure(result);
        }

        TempData["AgentNotice"] = "Agent availability updated for this project.";
        return RedirectToAction(nameof(Profile), new { id, projectVersions = IsProjectProfile });
    }

    [HttpGet("{id:guid}/versions/panel")]
    public async Task<IActionResult> VersionsPanel(
        Guid id,
        CancellationToken token,
        bool projectVersions = false)
    {
        Response.Headers.CacheControl = "no-store";
        var agent = await GetVersionScopeAsync(id, projectVersions, token);

        return agent is null ? NotFound() : PartialView("_AgentVersions", agent);
    }

    [HttpGet("{id:guid}/versions")]
    public async Task<IActionResult> Versions(Guid id, CancellationToken token, bool projectVersions = false)
    {
        var agent = await GetVersionScopeAsync(id, projectVersions, token);

        return agent is null
            ? NotFound()
            : RedirectToAction(nameof(Profile), new { id, tab = "versions", projectVersions = agent.ProjectId.HasValue });
    }

    [HttpGet("{id:guid}/versions/new", Name = "AgentDraftNew")]
    [HttpGet("{id:guid}/versions/{versionId:guid}/edit", Name = "AgentDraftEdit")]
    public async Task<IActionResult> Draft(
        [FromRoute] Guid id,
        [FromRoute] Guid? versionId,
        [FromQuery] Guid? sourceVersionId,
        CancellationToken token,
        [FromQuery] bool projectVersions = false)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest();
        }

        var project = await GetVersionProjectAsync(projectVersions, token);

        if (RequiresProjectVersions(projectVersions) && project is null)
        {
            return NotFound();
        }

        var query = new GetAgentDraftQuery(id, versionId, sourceVersionId, ProjectId: project?.Id);
        var result = await sender.Send(query, token);

        if (result.Status != AgentSelectionStatus.Found)
        {
            return SelectionFailure(result.Status);
        }

        ViewData["AgentId"] = id;
        ViewData["VersionId"] = versionId;
        ViewData["VersionProjectId"] = result.Agent!.ProjectId;
        SetDraftSource(result.Source);
        var form = new DraftForm
        {
            Instructions = result.Instructions,
            Model = result.Model,
            Temperature = result.Temperature
        };
        Response.Headers.Vary = "X-YuMes-Agent-Dialog";
        Response.Headers.CacheControl = "no-store";

        if (Request.Headers["X-YuMes-Agent-Dialog"] == "1")
        {
            return PartialView("_DraftForm", form);
        }

        return await ShowProfileWithDraftAsync(result.Agent!, form, token);
    }

    [HttpPost("{id:guid}/versions/new")]
    [HttpPost("{id:guid}/versions/{versionId:guid}/edit")]
    public async Task<IActionResult> Draft(
        [FromRoute] Guid id,
        [FromRoute] Guid? versionId,
        [FromForm] DraftForm form,
        [FromForm] Guid? sourceVersionId,
        [FromForm] Guid? projectId,
        [FromForm] bool projectVersions,
        CancellationToken token)
    {
        var project = await GetVersionProjectAsync(projectVersions, token);

        if (RequiresProjectVersions(projectVersions) && project is null)
        {
            return NotFound();
        }

        if (project?.Id != projectId)
        {
            return Conflict("The selected project changed. Reopen the editor.");
        }

        if (ModelState.TryGetValue(nameof(projectVersions), out var scopeState) && scopeState.Errors.Count > 0)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            var draft = await sender.Send(new GetAgentDraftQuery(id, versionId,
                versionId.HasValue ? null : sourceVersionId, Redisplay: true, ProjectId: projectId), token);

            if (draft.Status != AgentSelectionStatus.Found)
            {
                return SelectionFailure(draft.Status);
            }

            ViewData["AgentId"] = id;
            ViewData["VersionId"] = versionId;
            ViewData["VersionProjectId"] = projectId;
            SetDraftSource(draft.Source);
            return await ShowProfileWithDraftAsync(draft.Agent!, form, token);
        }

        AgentSaveResult result;

        if (project is not null)
        {
            result = versionId is Guid projectVersion
                ? await sender.Send(new UpdateProjectAgentDraftCommand(
                    project.Id, id, projectVersion, form.Instructions, form.Model, form.Temperature!.Value), token)
                : await sender.Send(new AddProjectAgentDraftCommand(
                    project.Id, id, form.Instructions, form.Model, form.Temperature!.Value), token);
        }
        else
        {
            result = versionId is Guid version
                ? await sender.Send(new UpdateAgentDraftCommand(
                    id, version, form.Instructions, form.Model, form.Temperature!.Value), token)
                : await sender.Send(new AddAgentDraftCommand(
                    id, form.Instructions, form.Model, form.Temperature!.Value), token);
        }

        return VersionResult(result, id, "Draft saved.", projectId);
    }

    private async Task<IActionResult> ShowProfileWithDraftAsync(
        AgentDetails agent,
        DraftForm form,
        CancellationToken token)
    {
        ViewData["SelectedProfileTab"] = "Versions";
        ViewData["OpenDraftForm"] = form;

        return await ShowAgentProfileAsync(agent.Id, agent.ProjectId.HasValue, token);
    }

    private void SetDraftSource(AgentVersionDetails? source)
    {
        if (source is null)
        {
            return;
        }

        ViewData["SourceVersionId"] = source.Id;
        ViewData["SourceVersionNumber"] = source.VersionNumber;
    }

    [HttpGet("{id:guid}/versions/{versionId:guid}/activate")]
    public Task<IActionResult> Activate(
        Guid id,
        Guid versionId,
        CancellationToken token,
        bool projectVersions = false) =>
        ShowConfirmationAsync(id, AgentConfirmationAction.Activate, token,
            versionId: versionId, projectVersions: projectVersions);

    [HttpPost("{id:guid}/versions/{versionId:guid}/activate"), ActionName(nameof(Activate))]
    public async Task<IActionResult> ConfirmActivation(
        [FromRoute] Guid id,
        [FromRoute] Guid versionId,
        [FromForm] string? confirmationName,
        [FromForm] Guid? projectId,
        [FromForm] bool projectVersions,
        CancellationToken token)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest();
        }

        var project = await GetVersionProjectAsync(projectVersions, token);

        if (RequiresProjectVersions(projectVersions) && project is null)
        {
            return NotFound();
        }

        if (project?.Id != projectId)
        {
            return Conflict("The selected project changed. Reopen the confirmation.");
        }

        var result = project is not null
            ? await sender.Send(new ActivateProjectAgentVersionCommand(project.Id, id, versionId, confirmationName), token)
            : await sender.Send(new ActivateAgentVersionCommand(id, versionId, confirmationName), token);

        return result == AgentSaveResult.ConfirmationMismatch
            ? await ShowConfirmationAsync(id, AgentConfirmationAction.Activate, token,
                mismatch: true, versionId: versionId, projectVersions: projectVersions)
            : VersionResult(result, id, "Version activated.", projectId);
    }

    [Authorize(Policy = YuMesAuthentication.OwnerPolicy)]
    [HttpGet("{id:guid}/delete")]
    public Task<IActionResult> Delete(
        Guid id,
        CancellationToken token) => ShowConfirmationAsync(id, AgentConfirmationAction.Delete, token);

    [Authorize(Policy = YuMesAuthentication.OwnerPolicy)]
    [HttpPost("{id:guid}/delete"), ActionName(nameof(Delete))]
    public async Task<IActionResult> ConfirmDelete(
        [FromRoute] Guid id,
        [FromForm] string? confirmationName,
        CancellationToken token)
    {
        var result = await sender.Send(new DeleteAgentCommand(id, confirmationName), token);
        return result == AgentSaveResult.ConfirmationMismatch ? await ShowConfirmationAsync(id, AgentConfirmationAction.Delete, token, true)
            : await ProfileResultAsync(result, null, "Agent deleted.", token);
    }

    private async Task<IActionResult> ShowConfirmationAsync(
        Guid id,
        AgentConfirmationAction action,
        CancellationToken token,
        bool mismatch = false,
        Guid? versionId = null,
        bool projectVersions = false)
    {
        Project? project = null;

        if (action == AgentConfirmationAction.Activate)
        {
            project = await GetVersionProjectAsync(projectVersions, token);

            if (RequiresProjectVersions(projectVersions) && project is null)
            {
                return NotFound();
            }
        }
        else if (action is (AgentConfirmationAction.Enable or AgentConfirmationAction.Disable)
            && await GetScopeAsync(token) is null)
        {
            return NotFound();
        }

        var query = new GetAgentConfirmationQuery(
            id, action == AgentConfirmationAction.Activate ? versionId : null, project?.Id);
        var result = await sender.Send(query, token);

        if (result.Status == AgentSelectionStatus.InvalidTransition)
        {
            return Failure(AgentSaveResult.InvalidTransition);
        }

        if (result.Status != AgentSelectionStatus.Found)
        {
            return SelectionFailure(result.Status);
        }

        Response.Headers.Vary = "X-YuMes-Agent-Dialog";
        Response.Headers.CacheControl = "no-store";
        ViewData["ProjectVersions"] = action == AgentConfirmationAction.Activate
            ? result.Agent!.ProjectId.HasValue
            : IsProjectProfile;
        var model = new AgentConfirmationViewModel(result.Agent!, action, mismatch, result.Version);

        if (mismatch)
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
        }

        return Request.Headers["X-YuMes-Agent-Dialog"] == "1"
            ? PartialView("_AgentConfirmation", model)
            : View("ConfirmAction", model);
    }

    private async Task<IActionResult> ShowProfileAsync(
        AgentForm form,
        CancellationToken token,
        AgentDetails? agent = null)
    {
        ViewData["ProjectVersions"] = IsProjectProfile;
        ViewData["Disciplines"] = new SelectList(await sender.Send(new ListDisciplinesQuery(), token), "Id", "Name");
        Response.Headers.Vary = "X-YuMes-Agent-Dialog";
        Response.Headers.CacheControl = "no-store";

        if (Request.Headers["X-YuMes-Agent-Dialog"] == "1")
        {
            return PartialView("_ProfileForm", form);
        }

        ViewData["OpenAgentForm"] = form;

        if (agent is null)
        {
            ViewData["AgentProject"] = await GetScopeAsync(token);
        }

        return agent is null
            ? View("Index", await sender.Send(new ListAgentsQuery(), token))
            : await ShowAgentProfileAsync(agent.Id, IsProjectProfile, token);
    }

    private async Task<IActionResult> ProfileResultAsync(
        AgentSaveResult result,
        AgentForm? form,
        string notice,
        CancellationToken token,
        Guid? id = null)
    {
        if (result == AgentSaveResult.Saved)
        {
            TempData["AgentNotice"] = notice;
            return id.HasValue
                ? RedirectToAction(nameof(Profile), new { id, projectVersions = IsProjectProfile })
                : RedirectToAction(nameof(Index));
        }

        if (result is (AgentSaveResult.DuplicateName or AgentSaveResult.InvalidDiscipline) && form is not null)
        {
            if (result == AgentSaveResult.InvalidDiscipline)
            {
                ModelState.AddModelError(nameof(form.DisciplineId), "Select an active discipline.");
            }
            else
            {
                ModelState.AddModelError(nameof(form.Name), "An agent with this name already exists.");
            }

            if (id is Guid agentId)
            {
                return await sender.Send(new GetAgentQuery(agentId), token) is { } agent ? await ShowProfileAsync(form, token, agent) : NotFound();
            }

            return await ShowProfileAsync(form, token);
        }

        return Failure(result);
    }

    private IActionResult VersionResult(AgentSaveResult result, Guid id, string notice, Guid? projectId)
    {
        if (result != AgentSaveResult.Saved)
        {
            return Failure(result);
        }

        TempData["AgentNotice"] = notice;
        return RedirectToAction(nameof(Profile), new { id, tab = "versions", projectVersions = projectId.HasValue });
    }

    private IActionResult SelectionFailure(AgentSelectionStatus status) => status switch
    {
        AgentSelectionStatus.NotFound => NotFound(),
        AgentSelectionStatus.InvalidSelection => BadRequest(),
        _ => Conflict()
    };

    private IActionResult Failure(AgentSaveResult result) => result switch
    {
        AgentSaveResult.NotFound => NotFound(),
        AgentSaveResult.InvalidTransition => Conflict("Only configured drafts and archived versions can be activated on a live catalog agent. Published versions cannot be edited."),
        _ => Conflict("This agent changed since it was loaded. Reload and try again.")
    };
}
