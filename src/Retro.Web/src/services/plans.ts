import type { PlanLimit } from '../models/plans';
import { api } from './api';

export const listPlans = () => api<PlanLimit[]>('/plans');
