import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiService } from './api.service';
import { Task } from '../models/models';

@Injectable({ providedIn: 'root' })
export class TaskService {
  private api = inject(ApiService);

  getTasks(): Observable<Task[]> {
    return this.api.get<Task[]>('/tasks');
  }

  getProjectTasks(projectId: string): Observable<Task[]> {
    return this.api.get<Task[]>(`/projects/${projectId}/tasks`);
  }

  getTask(id: string): Observable<Task> {
    return this.api.get<Task>(`/tasks/${id}`);
  }

  createTask(data: Partial<Task>): Observable<Task> {
    return this.api.post<Task>('/tasks', data);
  }

  updateTask(id: string, data: Partial<Task>): Observable<Task> {
    return this.api.put<Task>(`/tasks/${id}`, data);
  }

  deleteTask(id: string): Observable<void> {
    return this.api.delete<void>(`/tasks/${id}`);
  }
}
