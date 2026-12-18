import { h } from '@stencil/core';
import type { PlanLimit } from '../../../models/plans';
import type { Workspace } from '../../../models/workspaces';
import {
  formatHistoryWindow,
  formatLimit,
  formatLimitUsage,
} from '../../../utils/plans';

export interface PlanPanelProps {
  selected: Workspace;
  plans: PlanLimit[];
  busy: boolean;
  onTogglePlan: () => void;
}

export function renderPlanPanel({ selected, plans, busy, onTogglePlan }: PlanPanelProps) {
  const current = plans.find((plan) => plan.plan === selected.plan) ?? null;

  return (
    <section class="panel plan-panel">
      <div class="panel__header">
        <h2>Plan &amp; usage</h2>
        <span class={`badge ${selected.plan === 'Pro' ? 'badge--plan-pro' : 'badge--plan-free'}`}>
          {selected.plan} plan
        </span>
      </div>
      <div class="panel__body plan-panel__body">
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

        <div class="plan-panel__actions">
          {selected.role === 'Owner' ? (
            <button class="btn" type="button" disabled={busy} onClick={onTogglePlan}>
              {selected.plan === 'Free' ? 'Switch to Pro (manual)' : 'Switch to Free (manual)'}
            </button>
          ) : (
            <span class="muted">Only the owner can change the plan.</span>
          )}
        </div>

        {plans.length > 0 ? (
          <div class="plan-compare">
            {plans.map((plan) => (
              <article
                class={{
                  'plan-card': true,
                  'plan-card--current': plan.plan === selected.plan,
                }}
              >
                <div class="plan-card__head">
                  <h3>{plan.plan}</h3>
                  {plan.plan === selected.plan ? <span class="badge">Current</span> : null}
                </div>
                <dl class="plan-card__limits">
                  <div>
                    <dt>Workspaces</dt>
                    <dd>{formatLimit(plan.maxWorkspaces, 'workspace')}</dd>
                  </div>
                  <div>
                    <dt>Teams</dt>
                    <dd>{formatLimit(plan.maxTeamsPerWorkspace, 'team')}</dd>
                  </div>
                  <div>
                    <dt>Members</dt>
                    <dd>{formatLimit(plan.maxMembersPerWorkspace, 'member')}</dd>
                  </div>
                  <div>
                    <dt>Participants / retrospective</dt>
                    <dd>{formatLimit(plan.maxParticipantsPerRetrospective, 'participant')}</dd>
                  </div>
                  <div>
                    <dt>Session history</dt>
                    <dd>{formatHistoryWindow(plan.historyDays)}</dd>
                  </div>
                  <div>
                    <dt>Templates</dt>
                    <dd>{plan.allowsNonClassicTemplates ? 'All templates' : 'Classic only'}</dd>
                  </div>
                  <div>
                    <dt>Custom tabs</dt>
                    <dd>{plan.allowsCustomColumns ? 'Included' : 'Not included'}</dd>
                  </div>
                  <div>
                    <dt>CSV export</dt>
                    <dd>{plan.allowsCsvExport ? 'Included' : 'Markdown only'}</dd>
                  </div>
                </dl>
              </article>
            ))}
          </div>
        ) : null}
      </div>
    </section>
  );
}
