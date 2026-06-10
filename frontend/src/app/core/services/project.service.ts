import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiService } from './api.service';
import { Project, ProjectDetail, ProjectStats } from '../models/models';

@Injectable({ providedIn: 'root' })
export class ProjectService {
  private api = inject(ApiService);

  getProjects(): Observable<Project[]> {
    return this.api.get<Project[]>('/projects');
  }

  getProject(id: string): Observable<ProjectDetail> {
    return this.api.get<ProjectDetail>(`/projects/${id}`);
  }

  getProjectStats(id: string): Observable<ProjectStats> {
    return this.api.get<ProjectStats>(`/projects/${id}/stats`);
  }

  createProject(data: Partial<Project>): Observable<Project> {
    return this.api.post<Project>('/projects', data);
  }

  updateProject(id: string, data: Partial<Project>): Observable<Project> {
    return this.api.put<Project>(`/projects/${id}`, data);
  }

  deleteProject(id: string): Observable<void> {
    return this.api.delete<void>(`/projects/${id}`);
  }
}
