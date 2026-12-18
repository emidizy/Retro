import type { PlanLimit } from '../models/plans';

export function formatLimit(value: number | null, singular: string, plural = `${singular}s`): string {
  if (value === null) {
    return 'Unlimited';
  }

  return value === 1 ? `1 ${singular}` : `${value} ${plural}`;
}

export function formatLimitUsage(used: number, max: number | null): string {
  return max === null ? `${used} / Unlimited` : `${used} / ${max}`;
}

export function formatHistoryWindow(days: number | null): string {
  return days === null ? 'Unlimited' : `${days} days`;
}

export function describeFreePlan(plan: PlanLimit): string {
  const workspaces = formatLimit(plan.maxWorkspaces, 'workspace');
  const teams = formatLimit(plan.maxTeamsPerWorkspace, 'team');
  const members = plan.maxMembersPerWorkspace === null
    ? 'unlimited members'
    : `up to ${plan.maxMembersPerWorkspace} members`;
  return `Free includes ${workspaces}, ${teams} and ${members}.`;
}
