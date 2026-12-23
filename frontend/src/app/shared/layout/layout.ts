import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { SidebarNav } from '../sidebar-nav/sidebar-nav';

@Component({
  selector: 'app-layout',
  standalone: true,
  imports: [RouterOutlet, SidebarNav],
  templateUrl: './layout.html',
  styleUrl: './layout.scss'
})
export class Layout {}
