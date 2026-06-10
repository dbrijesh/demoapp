import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule, ActivatedRoute, Router } from '@angular/router';
import { ReactiveFormsModule, FormBuilder, FormGroup, Validators } from '@angular/forms';
import { ProjectService } from '../../../core/services/project.service';
import { UserService } from '../../../core/services/user.service';
import { User } from '../../../core/models/models';

@Component({
  selector: 'app-project-form',
  standalone: true,
  imports: [CommonModule, RouterModule, ReactiveFormsModule],
  templateUrl: './project-form.component.html',
  styleUrls: ['./project-form.component.scss']
})
export class ProjectFormComponent implements OnInit {
  private route = inject(ActivatedRoute);
  private router = inject(Router);
  private fb = inject(FormBuilder);
  private projectService = inject(ProjectService);
  private userService = inject(UserService);

  isEdit = signal(false);
  projectId = signal('');
  loading = signal(false);
  loadingProject = signal(false);
  error = signal('');
  users = signal<User[]>([]);

  form: FormGroup = this.fb.group({
    name: ['', [Validators.required, Validators.minLength(2)]],
    description: [''],
    status: ['Planning', Validators.required],
    startDate: ['', Validators.required],
    endDate: [''],
    ownerId: ['', Validators.required],
  });

  statusOptions = ['Planning', 'Active', 'OnHold', 'Completed', 'Cancelled'];

  ngOnInit(): void {
    this.loadUsers();
    const id = this.route.snapshot.paramMap.get('id');
    if (id) {
      this.isEdit.set(true);
      this.projectId.set(id);
      this.loadProject(id);
    }
  }

  loadUsers(): void {
    this.userService.getUsers().subscribe({
      next: (users) => this.users.set(users),
      error: (err) => console.error(err)
    });
  }

  loadProject(id: string): void {
    this.loadingProject.set(true);
    this.projectService.getProject(id).subscribe({
      next: (p) => {
        this.form.patchValue({
          name: p.name,
          description: p.description,
          status: p.status,
          startDate: p.startDate?.slice(0, 10),
          endDate: p.endDate?.slice(0, 10) || '',
          ownerId: p.ownerId,
        });
        this.loadingProject.set(false);
      },
      error: (err) => {
        console.error(err);
        this.loadingProject.set(false);
      }
    });
  }

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.loading.set(true);
    this.error.set('');

    const value = this.form.value;
    const owner = this.users().find(u => u.id === value.ownerId);
    const payload = {
      ...value,
      ownerName: owner?.fullName || '',
    };

    const obs$ = this.isEdit()
      ? this.projectService.updateProject(this.projectId(), payload)
      : this.projectService.createProject(payload);

    obs$.subscribe({
      next: (p) => {
        this.loading.set(false);
        this.router.navigate(['/projects', p.id]);
      },
      error: (err) => {
        console.error(err);
        this.error.set('Failed to save project. Please try again.');
        this.loading.set(false);
      }
    });
  }

  cancel(): void {
    if (this.isEdit()) {
      this.router.navigate(['/projects', this.projectId()]);
    } else {
      this.router.navigate(['/projects']);
    }
  }

  isInvalid(field: string): boolean {
    const c = this.form.get(field);
    return !!(c && c.invalid && (c.dirty || c.touched));
  }

  getStatusLabel(status: string): string {
    const map: Record<string, string> = { 'OnHold': 'On Hold' };
    return map[status] || status;
  }
}
