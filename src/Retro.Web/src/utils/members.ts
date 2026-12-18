import type { Team } from '../models/teams';
import type { WorkspaceMember } from '../models/workspaces';

export function memberAccessLabel(member: WorkspaceMember, teams: Team[]): string {
  if (member.role === 'Owner' || member.role === 'Admin' || member.teamAccessScope === 'AllTeams') {
    return 'All teams';
  }

  const teamNames = member.teamIds
    .map((teamId) => teams.find((team) => team.id === teamId)?.name)
    .filter((name): name is string => Boolean(name));
  if (teamNames.length > 0) {
    return `Teams: ${teamNames.join(', ')}`;
  }

  return member.teamIds.length > 0 ? `${member.teamIds.length} team(s)` : 'No teams assigned';
}
