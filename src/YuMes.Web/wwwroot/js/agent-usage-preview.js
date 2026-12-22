(() => {
    'use strict';

    // Deterministic synthetic fixtures. No runtime, network, credentials or persisted project data.
    const projects = ['Commerce API', 'Customer Portal', 'Platform Modernization'];
    const tools = ['Search repository', 'Get work item', 'Create pull request', 'Create issue'];
    const skills = ['Code review', 'Requirements analysis', 'Test design'];
    const models = ['GPT-4.1', 'GPT-4.1 mini'];
    const today = new Date();
    today.setHours(12, 0, 0, 0);
    const runs = Array.from({ length: 180 }, (_, i) => {
        const day = Math.floor(i / 6);
        const date = new Date(today);
        date.setDate(date.getDate() - day);
        date.setHours(16 - (i % 6), (i * 13) % 60);
        const input = 2100 + (i * 379) % 8300;
        const output = 500 + (i * 137) % 1900;
        const model = models[i % 2];
        const failed = i % 13 === 4;
        return {
            id: 'DEMO-' + String(180 - i).padStart(4, '0'), day, date,
            project: projects[(i + day) % projects.length], version: i % 5 ? 'v2' : 'v1', model,
            status: failed ? 'Failed' : 'Succeeded', input, output, cached: Math.floor(input * ((i % 4) / 10)),
            cost: (input * (model === models[0] ? 2 : .4) + output * (model === models[0] ? 8 : 1.6)) / 1e6,
            duration: 2.4 + (i * 13 % 85) / 10,
            calls: [{ name: tools[i % tools.length], failed: false, duration: .3 + (i % 9) / 10 },
                { name: tools[(i + 1) % tools.length], failed, duration: .5 + (i % 11) / 10 }],
            skill: skills[(i + day) % skills.length], skillVersion: i % 4 ? 'v2' : 'v1'
        };
    });
    const number = n => n.toLocaleString('en-US');
    const money = n => '$' + n.toFixed(2);
    const seconds = n => n.toFixed(1) + ' s';
    const rate = (n, total) => total ? (100 * n / total).toFixed(1) + '%' : '—';
    const timestamp = date => date.toLocaleString('en-US', { month: 'short', day: 'numeric', hour: 'numeric', minute: '2-digit' });
    const dateLabel = date => date.toLocaleDateString('en-US', { month: 'short', day: 'numeric' });
    const sum = (rows, field) => rows.reduce((total, row) => total + row[field], 0);
    const successful = rows => rows.filter(row => row.status === 'Succeeded').length;
    const average = (rows, field) => rows.length ? sum(rows, field) / rows.length : 0;
    const tokens = rows => sum(rows, 'input') + sum(rows, 'output');
    const totalCalls = rows => rows.reduce((n, row) => n + row.calls.length, 0);
    const panel = (title, body) => '<section class="panel studio-profile-panel"><h2>' + title + '</h2>' + body + '</section>';
    const metrics = items => '<dl class="agent-preview-kpis">' + items.map(([label, value]) =>
        '<div class="panel"><dt>' + label + '</dt><dd>' + value + '</dd></div>').join('') + '</dl>';
    const table = (title, heads, rows) => panel(title, '<div class="agent-preview-table-wrap" tabindex="0" role="region" aria-label="' + title + '"><table class="agent-preview-table" aria-label="' + title + '"><thead><tr>' +
        heads.map(h => '<th scope="col">' + h + '</th>').join('') + '</tr></thead><tbody>' +
        (rows.length ? rows.map(r => '<tr>' + r.map(c => '<td>' + c + '</td>').join('') + '</tr>').join('') :
            '<tr><td colspan="' + heads.length + '">No sample records match the filters.</td></tr>') + '</tbody></table></div>');
    const overview = (rows, period) => metrics([
        ['Executions', number(rows.length)], ['Success rate', rate(successful(rows), rows.length)],
        ['Total tokens', number(tokens(rows))], ['Estimated cost', money(sum(rows, 'cost'))],
        ['Tool calls', number(totalCalls(rows))], ['Average run time', rows.length ? seconds(average(rows, 'duration')) : '—']
    ]) + trend(rows, period);
    function trend(rows, period) {
        const days = Array.from({ length: period }, (_, index) => {
            const day = period - index - 1;
            const date = new Date(today);
            date.setDate(date.getDate() - day);
            const entries = rows.filter(r => r.day === day);
            return { label: dateLabel(date), total: entries.length, good: successful(entries) };
        });
        const max = Math.max(1, ...days.map(d => d.total));
        return panel('Execution trends', '<p>Daily successful and failed sample executions.</p><div class="agent-preview-legend"><span>Successful</span><span>Failed</span></div><div class="agent-preview-chart" tabindex="0" role="region" aria-label="Daily execution counts">' +
            days.map(d => '<div class="agent-preview-bar-row"><span>' + d.label + '</span><div class="agent-preview-bar-track"><span class="agent-preview-bar-success" style="width:' + (100 * d.good / max) + '%"></span><span class="agent-preview-bar-failed" style="width:' + (100 * (d.total - d.good) / max) + '%"></span></div><span>' + d.good + ' / ' + (d.total - d.good) + '</span></div>').join('') +
            '</div>');
    }
    function toolUsage(rows) {
        return table('Tool usage', ['Tool', 'Calls', 'Successful', 'Failed', 'Success rate', 'Avg. time', 'Last used'],
            tools.map(name => {
                const matching = rows.filter(r => r.calls.some(c => c.name === name));
                const calls = matching.flatMap(r => r.calls.filter(c => c.name === name));
                const succeeded = calls.filter(c => !c.failed).length;
                return [name, number(calls.length), number(succeeded), number(calls.length - succeeded), rate(succeeded, calls.length),
                    calls.length ? seconds(average(calls, 'duration')) : '—', matching.length ? timestamp(matching[0].date) : '—'];
            }));
    }
    function modelUsage(rows) {
        return metrics([['Model requests', number(rows.length)], ['Input tokens', number(sum(rows, 'input'))],
            ['Output tokens', number(sum(rows, 'output'))], ['Cached input tokens', number(sum(rows, 'cached'))],
            ['Estimated cost', money(sum(rows, 'cost'))]]) +
            table('Usage by model', ['Model', 'Requests', 'Input', 'Output', 'Cached input', 'Avg. response', 'Est. cost'],
                models.map(model => {
                    const group = rows.filter(r => r.model === model);
                    return [model, number(group.length), number(sum(group, 'input')), number(sum(group, 'output')),
                        number(sum(group, 'cached')), group.length ? seconds(average(group, 'duration') * .65) : '—', money(sum(group, 'cost'))];
                }));
    }
    function skillUsage(rows) {
        return table('Skill usage', ['Skill', 'Version', 'Loads', 'Last loaded'], skills.flatMap(skill => ['v2', 'v1'].map(version => {
            const group = rows.filter(r => r.skill === skill && r.skillVersion === version);
            return [skill, version, number(group.length), group.length ? timestamp(group[0].date) : '—'];
        })));
    }
    function projectUsage(rows) {
        return table('Usage by project', ['Sample project', 'Executions', 'Success rate', 'Tool calls', 'Tokens', 'Estimated cost'],
            projects.map(project => {
                const group = rows.filter(r => r.project === project);
                return [project, number(group.length), rate(successful(group), group.length), number(totalCalls(group)), number(tokens(group)), money(sum(group, 'cost'))];
            }));
    }
    function executions(rows) {
        if (!rows.length) return panel('Execution history', '<p>No sample executions match the filters.</p>');
        return panel('Execution history', '<p>' + number(rows.length) + ' matching sample executions. Expand a run to inspect its trace.</p><div class="agent-preview-runs">' +
            rows.map(r => '<details class="agent-preview-run"><summary><span><strong>' + r.id + '</strong><small>' + r.project + ' · ' + timestamp(r.date) +
                '</small></span><span class="agent-preview-status" data-result="' + r.status + '">' + r.status + '</span><span>' + seconds(r.duration) +
                '</span></summary><div class="agent-preview-run-body"><dl class="studio-metadata"><div><dt>Version</dt><dd>' + r.version +
                '</dd></div><div><dt>Model</dt><dd>' + r.model + '</dd></div><div><dt>Tokens</dt><dd>' + number(r.input + r.output) +
                '</dd></div><div><dt>Est. cost</dt><dd>' + money(r.cost) + '</dd></div></dl><h3>Example trace</h3><ol class="agent-preview-trace"><li>Context prepared</li><li>Skill loaded: ' + r.skill + ' ' + r.skillVersion +
                '</li><li>Model request: ' + r.model + ' · ' + number(r.input) + ' input / ' + number(r.output) + ' output tokens</li>' +
                r.calls.map(c => '<li>' + c.name + ' · ' + seconds(c.duration) + ' · ' + (c.failed ? 'Failed' : 'Succeeded') + '</li>').join('') +
                '<li>' + (r.status === 'Failed' ? 'Example error: tool response timed out' : 'Run completed successfully') + '</li></ol></div></details>').join('') + '</div>');
    }
    for (const root of document.querySelectorAll('[data-agent-preview]')) {
        const output = root.querySelector('[data-preview-content]');
        const tabs = [...root.querySelectorAll('[data-usage-section]')];
        let section = 'overview';
        const value = field => root.querySelector('[data-preview-filter="' + field + '"]')?.value ?? 'all';
        const render = () => {
            const period = Number(value('period'));
            const rows = runs.filter(r => r.day < period &&
                (value('project') === 'all' || r.project === value('project')) &&
                (value('version') === 'all' || r.version === value('version')) &&
                (value('status') === 'all' || r.status === value('status')));
            if (root.dataset.agentPreview === 'executions') output.innerHTML = executions(rows);
            else {
                const screens = { overview: () => overview(rows, period), trends: () => trend(rows, period), tools: () => toolUsage(rows),
                    models: () => modelUsage(rows), skills: () => skillUsage(rows), projects: () => projectUsage(rows) };
                output.innerHTML = screens[section]();
            }
        };
        root.addEventListener('change', event => { if (event.target.matches('[data-preview-filter]')) render(); });
        for (const tab of tabs) tab.addEventListener('click', () => {
            section = tab.dataset.usageSection;
            tabs.forEach(item => item.setAttribute('aria-pressed', String(item === tab)));
            render();
        });
        render();
    }
})();
