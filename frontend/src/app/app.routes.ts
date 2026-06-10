import { Routes } from '@angular/router';
import { DashboardComponent } from './features/dashboard/dashboard.component';
import { ProjectListComponent } from './features/projects/project-list/project-list.component';
import { ProjectDetailComponent } from './features/projects/project-detail/project-detail.component';
import { ProjectFormComponent } from './features/projects/project-form/project-form.component';
import { TaskBoardComponent } from './features/tasks/task-board/task-board.component';
import { UserListComponent } from './features/users/user-list/user-list.component';

export const routes: Routes = [
  { path: '', redirectTo: 'dashboard', pathMatch: 'full' },
  { path: 'dashboard', component: DashboardComponent },
  { path: 'projects', component: ProjectListComponent },
  { path: 'projects/new', component: ProjectFormComponent },
  { path: 'projects/:id', component: ProjectDetailComponent },
  { path: 'projects/:id/edit', component: ProjectFormComponent },
  { path: 'tasks', component: TaskBoardComponent },
  { path: 'users', component: UserListComponent },
];
