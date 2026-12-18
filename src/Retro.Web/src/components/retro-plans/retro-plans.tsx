import { Component, Prop, State, Watch, h } from '@stencil/core';
import type { PlanLimit } from '../../models/plans';
import type { Workspace, WorkspacePlan } from '../../models/workspaces';
import { listPlans } from '../../services/plans';
import { navigate } from '../../services/router';
import { listWorkspaces, updateWorkspacePlan } from '../../services/workspaces';
import { describeError } from '../../utils/format';
import { formatHistoryWindow, formatLimitUsage } from '../../utils/plans';

const PlanDescriptions: Record<WorkspacePlan, string> = {
  Free: 'For trying out retrospectives with a small team.',
  Pro: 'For growing teams that need more room and flexibility.',
};

function formatPlanAllowance(value: number | null, singular: string, plural = `${singular}s`): string {
  if (value === null) {
    return `Unlimited ${plural}`;
  }

  return value === 1 ? `1 ${singular}` : `${value} ${plural}`;
}

function planFeatures(plan: PlanLimit): string[] {
  const features = [
    formatPlanAllowance(plan.maxWorkspaces, 'workspace'),
    formatPlanAllowance(plan.maxTeamsPerWorkspace, 'team'),
    plan.maxMembersPerWorkspace === null
      ? 'Unlimited members'
      : `Up to ${plan.maxMembersPerWorkspace} members`,
    plan.maxParticipantsPerRetrospective === null
      ? 'Unlimited participants per retrospective'
      : `Up to ${plan.maxParticipantsPerRetrospective} participants per retrospective`,
    plan.historyDays === null
      ? 'Unlimited session history'
      : `${plan.historyDays} days of session history`,
    plan.allowsNonClassicTemplates ? 'All retrospective templates' : 'Classic template',
  ];

  if (plan.allowsCustomColumns) {
    features.push('Custom tabs');
  }

  features.push(plan.allowsCsvExport ? 'CSV and Markdown export' : 'Markdown export');
  if (plan.allowsTeamNotifications) {
    features.push('Team email notifications');
  }
  if (plan.allowsSummarySharing) {
    features.push('Share summary with teams');
  }
  return features;
}

@Component({
  tag: 'retro-plans',
  styleUrl: 'retro-plans.css',
  shadow: false,
})
export class RetroPlans {
  @Prop() workspaceId!: string;

  @State() private workspace: Workspace | null = null;

  @State() private workspaces: Workspace[] = [];

  @State() private plans: PlanLimit[] = [];

  @State() private loading = true;

  @State() private busy = false;

  @State() private error: string | null = null;

  @State() private actionError: string | null = null;

  connectedCallback() {
    void this.load();
  }

  @Watch('workspaceId')
  workspaceIdChanged() {
    this.syncWorkspace();
  }

  private syncWorkspace(): void {
    if (this.workspaces.length === 0) {
      return;
    }

    const found = this.workspaces.find((workspace) => workspace.id === this.workspaceId) ?? null;
    this.workspace = found;
    this.error = found ? null : 'Workspace not found.';
  }

  private async load(): Promise<void> {
    this.loading = true;
    this.error = null;
    try {
      const [workspaces, plans] = await Promise.all([listWorkspaces(), listPlans()]);
      this.workspaces = workspaces;
      this.plans = plans;
      this.workspace = workspaces.find((workspace) => workspace.id === this.workspaceId) ?? null;
      if (!this.workspace) {
        this.error = 'Workspace not found.';
      }
    } catch (error) {
      this.error = describeError(error, 'Could not load the plan.');
    } finally {
      this.loading = false;
    }
  }

  private selectWorkspace(event: Event): void {
    const workspaceId = (event.target as HTMLSelectElement).value;
    navigate(`/plans/${workspaceId}`);
  }

  private async switchPlan(plan: WorkspacePlan): Promise<void> {
    const workspace = this.workspace;
    if (!workspace || workspace.role !== 'Owner' || workspace.plan === plan) {
      return;
    }

    this.busy = true;
    this.actionError = null;
    try {
      const updated = await updateWorkspacePlan(workspace.id, plan);
      this.workspace = updated;
      this.workspaces = this.workspaces.map((item) => (item.id === updated.id ? updated : item));
    } catch (error) {
      this.actionError = describeError(error, 'Could not change the plan.');
    } finally {
      this.busy = false;
    }
  }

  render() {
    if (this.loading) {
      return (
        <div class="page">
          <p class="muted">
            <span class="spinner" aria-hidden="true"></span> Loading plans…
          </p>
        </div>
      );
    }

    const workspace = this.workspace;
    if (this.error || !workspace) {
      return (
        <div class="page">
          <p class="error-banner" role="alert">
            {this.error ?? 'Workspace not found.'}
          </p>
          <p>
            <button class="btn" type="button" onClick={() => navigate('/')}>
              Back to workspaces
            </button>
          </p>
        </div>
      );
    }

    const current = this.plans.find((plan) => plan.plan === workspace.plan) ?? null;

    return (
      <div class="page plan-view-page">
        <p class="no-print">
          <button class="btn btn--ghost btn--small" type="button" onClick={() => navigate('/')}>
            ← Workspaces
          </button>
        </p>

        {this.actionError ? (
          <p class="error-banner" role="alert">
            {this.actionError}
          </p>
        ) : null}

        <section class="panel plan-panel">
          <div class="plan-panel__intro">
            <p class="eyebrow">{workspace.name} · Workspace plan</p>
            <h1>Choose your plan</h1>
            <p class="muted">Simple limits for small teams, with more room as you grow.</p>
            {this.workspaces.length > 1 ? (
              <label class="plan-view__workspace">
                <span class="muted">Workspace</span>
                <select class="select" onChange={(event) => this.selectWorkspace(event)}>
                  {this.workspaces.map((item) => (
                    <option value={item.id} selected={item.id === workspace.id}>
                      {item.name}
                    </option>
                  ))}
                </select>
              </label>
            ) : null}
          </div>

          <div class="plan-panel__body">
            {current ? (
              <div class="plan-usage">
                <div class="plan-usage__item">
                  <span class="muted">Teams</span>
                  <strong>{formatLimitUsage(workspace.teamCount, current.maxTeamsPerWorkspace)}</strong>
                </div>
                <div class="plan-usage__item">
                  <span class="muted">Members</span>
                  <strong>{formatLimitUsage(workspace.memberCount, current.maxMembersPerWorkspace)}</strong>
                </div>
                <div class="plan-usage__item">
                  <span class="muted">Participants / retrospective</span>
                  <strong>{current.maxParticipantsPerRetrospective === null ? 'Unlimited' : `Up to ${current.maxParticipantsPerRetrospective}`}</strong>
                </div>
                <div class="plan-usage__item">
                  <span class="muted">Session history</span>
                  <strong>{formatHistoryWindow(current.historyDays)}</strong>
                </div>
              </div>
            ) : (
              <p class="muted">Plan limits are unavailable.</p>
            )}

            {this.plans.length > 0 ? (
              <div class="plan-pricing">
                {this.plans.map((plan) => {
                  const isCurrent = plan.plan === workspace.plan;
                  const isPro = plan.plan === 'Pro';
                  const canSwitch = workspace.role === 'Owner';
                  const ctaLabel = isCurrent
                    ? 'Current plan'
                    : canSwitch
                      ? `Switch to ${plan.plan}`
                      : 'Owner only';

                  return (
                    <article
                      class={{
                        'pricing-card': true,
                        'pricing-card--featured': isPro,
                        'pricing-card--current': isCurrent,
                      }}
                    >
                      <div class="pricing-card__head">
                        {isCurrent ? (
                          <span class="pricing-card__flag pricing-card__flag--current">Current plan</span>
                        ) : isPro ? (
                          <span class="pricing-card__flag">Recommended</span>
                        ) : (
                          <span class="pricing-card__flag pricing-card__flag--quiet">No cost</span>
                        )}
                        <h2 class="pricing-card__name">{plan.plan}</h2>
                        <p class="pricing-card__description">{PlanDescriptions[plan.plan]}</p>
                      </div>

                      <button
                        class={{
                          'pricing-cta': true,
                          'pricing-cta--primary': !isCurrent && canSwitch && isPro,
                          'pricing-cta--current': isCurrent,
                        }}
                        type="button"
                        disabled={this.busy || isCurrent || !canSwitch}
                        title={!isCurrent && !canSwitch ? 'Only the workspace owner can change the plan.' : undefined}
                        onClick={isCurrent || !canSwitch ? undefined : () => void this.switchPlan(plan.plan)}
                      >
                        {ctaLabel}
                      </button>

                      <ul class="pricing-card__features">
                        {planFeatures(plan).map((feature) => (
                          <li>
                            <svg class="pricing-card__check" viewBox="0 0 24 24" aria-hidden="true">
                              <path d="M5 12.5l4.2 4.2L19 7" />
                            </svg>
                            <span>{feature}</span>
                          </li>
                        ))}
                      </ul>
                    </article>
                  );
                })}
              </div>
            ) : null}
          </div>
        </section>
      </div>
    );
  }
}
