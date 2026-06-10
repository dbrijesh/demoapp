import { Injectable, inject } from '@angular/core';
import { Observable, forkJoin, of } from 'rxjs';
import { map, catchError, switchMap } from 'rxjs/operators';
import { ApiService } from './api.service';
import { Milestone, Project } from '../models/models';
import { ProjectService } from './project.service';

@Injectable({ providedIn: 'root' })
export class MilestoneService {
  private api = inject(ApiService);
  private projectService = inject(ProjectService);

  getMilestones(projectId: string): Observable<Milestone[]> {
    return this.api.get<Milestone[]>(`/projects/${projectId}/milestones`);
  }

  getMilestone(id: string): Observable<Milestone> {
    return this.api.get<Milestone>(`/milestones/${id}`);
  }

  /** Fetches all milestones by loading all projects first, then their milestones in parallel. */
  getAllMilestones(): Observable<Milestone[]> {
    return this.projectService.getProjects().pipe(
      switchMap((projects: Project[]) => {
        if (projects.length === 0) return of([]);
        const requests = projects.map(p =>
          this.getMilestones(p.id).pipe(catchError(() => of([] as Milestone[])))
        );
        return forkJoin(requests).pipe(
          map((results: Milestone[][]) => ([] as Milestone[]).concat(...results))
        );
      }),
      catchError(() => of([] as Milestone[]))
    );
  }

  createMilestone(projectId: string, data: Partial<Milestone>): Observable<Milestone> {
    return this.api.post<Milestone>(`/projects/${projectId}/milestones`, data);
  }

  updateMilestone(id: string, data: Partial<Milestone>): Observable<Milestone> {
    return this.api.put<Milestone>(`/milestones/${id}`, data);
  }

  deleteMilestone(id: string): Observable<void> {
    return this.api.delete<void>(`/milestones/${id}`);
  }
}
