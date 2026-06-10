import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { UserService } from '../../../core/services/user.service';
import { User } from '../../../core/models/models';
import { UserFormComponent } from '../user-form/user-form.component';

@Component({
  selector: 'app-user-list',
  standalone: true,
  imports: [CommonModule, UserFormComponent],
  templateUrl: './user-list.component.html',
  styleUrls: ['./user-list.component.scss']
})
export class UserListComponent implements OnInit {
  private userService = inject(UserService);

  loading = signal(true);
  error = signal('');
  users = signal<User[]>([]);
  showForm = signal(false);
  editingUser = signal<User | null>(null);

  ngOnInit(): void {
    this.loadUsers();
  }

  loadUsers(): void {
    this.loading.set(true);
    this.error.set('');
    this.userService.getUsers().subscribe({
      next: (u) => { this.users.set(u); this.loading.set(false); },
      error: (err) => {
        console.error(err);
        this.error.set('Failed to load users.');
        this.loading.set(false);
      }
    });
  }

  openAddUser(): void {
    this.editingUser.set(null);
    this.showForm.set(true);
  }

  openEditUser(user: User): void {
    this.editingUser.set(user);
    this.showForm.set(true);
  }

  onFormClose(): void {
    this.showForm.set(false);
    this.editingUser.set(null);
  }

  onUserSaved(user: User): void {
    if (this.editingUser()) {
      this.users.update(list => list.map(u => u.id === user.id ? user : u));
    } else {
      this.users.update(list => [...list, user]);
    }
    this.onFormClose();
  }

  toggleActive(user: User): void {
    const updated = { ...user, isActive: !user.isActive };
    this.userService.updateUser(user.id, updated).subscribe({
      next: (u) => this.users.update(list => list.map(x => x.id === u.id ? u : x)),
      error: (err) => console.error(err)
    });
  }

  getAvatarColor(role: string): string {
    const map: Record<string, string> = {
      'Developer': '#003087',
      'Designer': '#7C3AED',
      'Manager': '#059669',
      'Lead': '#D97706',
      'QA': '#DC2626',
      'DevOps': '#0891B2',
    };
    return map[role] || '#6B7280';
  }

  getRoleBadgeClass(role: string): string {
    const map: Record<string, string> = {
      'Developer': 'role-dev',
      'Designer': 'role-design',
      'Manager': 'role-manager',
      'Lead': 'role-lead',
      'QA': 'role-qa',
      'DevOps': 'role-devops',
    };
    return map[role] || 'role-default';
  }

  getInitials(user: User): string {
    return `${user.firstName.slice(0,1)}${user.lastName.slice(0,1)}`.toUpperCase();
  }
}
