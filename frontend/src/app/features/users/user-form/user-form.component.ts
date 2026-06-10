import { Component, OnInit, Input, Output, EventEmitter, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ReactiveFormsModule, FormBuilder, FormGroup, Validators } from '@angular/forms';
import { UserService } from '../../../core/services/user.service';
import { User, UserRole } from '../../../core/models/models';

@Component({
  selector: 'app-user-form',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  templateUrl: './user-form.component.html',
  styleUrls: ['./user-form.component.scss']
})
export class UserFormComponent implements OnInit {
  @Input() user: User | null = null;
  @Output() saved = new EventEmitter<User>();
  @Output() cancelled = new EventEmitter<void>();

  private fb = inject(FormBuilder);
  private userService = inject(UserService);

  loading = signal(false);
  error = signal('');

  form: FormGroup = this.fb.group({
    firstName: ['', [Validators.required, Validators.minLength(2)]],
    lastName: ['', [Validators.required, Validators.minLength(2)]],
    email: ['', [Validators.required, Validators.email]],
    role: ['Developer', Validators.required],
    department: ['', Validators.required],
  });

  roleOptions: UserRole[] = ['Developer', 'Designer', 'Manager', 'Lead', 'QA', 'DevOps'];

  get isEdit(): boolean {
    return !!this.user;
  }

  ngOnInit(): void {
    if (this.user) {
      this.form.patchValue({
        firstName: this.user.firstName,
        lastName: this.user.lastName,
        email: this.user.email,
        role: this.user.role,
        department: this.user.department,
      });
    }
  }

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.loading.set(true);
    this.error.set('');

    const value = this.form.value;
    const payload: Partial<User> = {
      ...value,
      fullName: `${value.firstName} ${value.lastName}`,
      isActive: this.user?.isActive ?? true,
    };

    const obs$ = this.isEdit
      ? this.userService.updateUser(this.user!.id, payload)
      : this.userService.createUser(payload);

    obs$.subscribe({
      next: (u) => {
        this.loading.set(false);
        this.saved.emit(u);
      },
      error: (err) => {
        console.error(err);
        this.error.set('Failed to save user. Please try again.');
        this.loading.set(false);
      }
    });
  }

  close(): void {
    this.cancelled.emit();
  }

  isInvalid(field: string): boolean {
    const c = this.form.get(field);
    return !!(c && c.invalid && (c.dirty || c.touched));
  }
}
