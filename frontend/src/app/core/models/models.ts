export interface Project {
  id: string;
  name: string;
  description: string;
  status: ProjectStatus;
  startDate: string;
  endDate?: string;
  ownerId: string;
  ownerName: string;
  createdAt: string;
  updatedAt: string;
  taskCount: number;
  completedTaskCount: number;
  milestoneCount: number;
}

export interface ProjectDetail extends Project {
  milestones: Milestone[];
  tasks: Task[];
}

export interface ProjectStats {
  totalTasks: number;
  completedTasks: number;
  overdueTasks: number;
  totalMilestones: number;
  completedMilestones: number;
  completionPercentage: number;
  tasksByStatus: Record<string, number>;
  tasksByPriority: Record<string, number>;
}

export interface Milestone {
  id: string;
  projectId: string;
  name: string;
  description: string;
  dueDate: string;
  completedAt?: string;
  status: MilestoneStatus;
  taskCount: number;
  completedTaskCount: number;
}

export interface Task {
  id: string;
  projectId: string;
  projectName: string;
  milestoneId?: string;
  milestoneName?: string;
  title: string;
  description: string;
  status: TaskStatus;
  priority: TaskPriority;
  assigneeId?: string;
  assigneeName?: string;
  dueDate?: string;
  createdAt: string;
  updatedAt: string;
}

export interface User {
  id: string;
  firstName: string;
  lastName: string;
  fullName: string;
  email: string;
  role: UserRole;
  department: string;
  isActive: boolean;
}

export interface Attachment {
  id: string;
  projectId: string;
  fileName: string;
  contentType: string;
  fileSizeBytes: number;
  uploadedById: string;
  uploadedByName: string;
  uploadedAt: string;
  downloadUrl: string;
}

export interface DashboardStats {
  totalProjects: number;
  activeProjects: number;
  activeTasks: number;
  overdueItems: number;
  teamMembers: number;
}

export type ProjectStatus = 'Planning' | 'Active' | 'OnHold' | 'Completed' | 'Cancelled';
export type MilestoneStatus = 'Pending' | 'InProgress' | 'Completed' | 'Missed';
export type TaskStatus = 'Todo' | 'InProgress' | 'InReview' | 'Done' | 'Blocked';
export type TaskPriority = 'Low' | 'Medium' | 'High' | 'Critical';
export type UserRole = 'Developer' | 'Designer' | 'Manager' | 'Lead' | 'QA' | 'DevOps';
