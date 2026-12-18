import { h } from '@stencil/core';
import type { PlanLimit } from '../../../models/plans';
import type { Workspace, WorkspacePlan } from '../../../models/workspaces';
import { formatHistoryWindow, formatLimitUsage } from '../../../utils/plans';

export interface PlanPanelProps {
  selected: Workspace;
  plans: PlanLimit[];
  busy: boolean;
  onTogglePlan: () => void;
}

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
  return features;
}

export function renderPlanPanel({ selected, plans, busy, onTogglePlan }: PlanPanelProps) {
  const current = plans.find((plan) => plan.plan === selected.plan) ?? null;

  return (
    <section class="panel plan-panel">
      <div class="plan-panel__intro">
        <p class="eyebrow">Workspace plan</p>
        <h2>Choose your plan</h2>
        <p class="muted">Simple limits for small teams, with more room as you grow.</p>
      </div>

      <div class="plan-panel__body">
        {current ? (
          <div class="plan-usage">
            <div class="plan-usage__item">
              <span class="muted">Teams</span>
              <strong>{formatLimitUsage(selected.teamCount, current.maxTeamsPerWorkspace)}</strong>
            </div>
            <div class="plan-usage__item">
              <span class="muted">Members</span>
              <strong>{formatLimitUsage(selected.memberCount, current.maxMembersPerWorkspace)}</strong>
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

        {plans.length > 0 ? (
          <div class="plan-pricing">
            {plans.map((plan) => {
              const isCurrent = plan.plan === selected.plan;
              const isPro = plan.plan === 'Pro';
              const canSwitch = selected.role === 'Owner';
              const ctaLabel = isCurrent
                ? 'Current plan'
                : canSwitch
                  ? `Switch to ${plan.plan} (manual)`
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
                    <h3 class="pricing-card__name">{plan.plan}</h3>
                    <p class="pricing-card__description">{PlanDescriptions[plan.plan]}</p>
                  </div>

                  <button
                    class={{
                      'pricing-cta': true,
                      'pricing-cta--primary': !isCurrent && canSwitch && isPro,
                      'pricing-cta--current': isCurrent,
                    }}
                    type="button"
                    disabled={busy || isCurrent || !canSwitch}
                    title={!isCurrent && !canSwitch ? 'Only the workspace owner can change the plan.' : undefined}
                    onClick={isCurrent || !canSwitch ? undefined : onTogglePlan}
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
  );
}
