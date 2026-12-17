import { Component, effect, input, output, inject } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { CreateTicketRequest, TicketPriority } from '../../core/ticket.models';
import { minimumTrimmedLength, priorityLabel } from '../../shared/ticket-display';

@Component({
  imports: [ReactiveFormsModule],
  selector: 'app-create-ticket-dialog',
  templateUrl: './create-ticket-dialog.component.html',
})
export class CreateTicketDialogComponent {
  private readonly formBuilder = inject(FormBuilder);
  readonly open = input(false);
  readonly submitting = input(false);
  readonly close = output<void>();
  readonly submit = output<CreateTicketRequest>();
  readonly priorities: TicketPriority[] = ['Critical', 'High', 'Medium', 'Low'];
  readonly form = this.formBuilder.nonNullable.group({
    title: ['', [Validators.required, minimumTrimmedLength(5), Validators.maxLength(120)]],
    description: ['', [Validators.required, minimumTrimmedLength(10), Validators.maxLength(2000)]],
    priority: ['Medium' as TicketPriority, Validators.required],
  });

  priorityLabel = priorityLabel;

  constructor() {
    effect(() => {
      if (this.open()) this.form.reset({ title: '', description: '', priority: 'Medium' });
    });
  }

  invalid(field: 'title' | 'description'): boolean {
    const control = this.form.controls[field];
    return control.invalid && (control.dirty || control.touched);
  }

  submitForm(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const value = this.form.getRawValue();
    this.submit.emit({
      title: value.title.trim(),
      description: value.description.trim(),
      priority: value.priority,
    });
  }
}
