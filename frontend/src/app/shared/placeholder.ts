import { Component, inject } from '@angular/core';
import { ActivatedRoute } from '@angular/router';

// TEMPORARY: stands in for pages we haven't built yet. The heading comes from the route's data.
@Component({
  selector: 'app-placeholder',
  template: `
    <h1>{{ title }}</h1>
    <p>This page is coming soon.</p>
  `
})
export class Placeholder {
  protected readonly title = inject(ActivatedRoute).snapshot.data['title'] as string;
}