# Phase 1 Acceptance Checklist

## Brain Dump

- [x] Capture free-form text quickly.
- [x] Automatically classify as Task, Goal, Habit, or Note.
- [x] Preserve the raw input and processing status.
- [x] Display recent captures, including Note classifications.
- [x] Fall back locally when the API is unavailable or AI consent is disabled.

## Tasks

- [x] Create, edit, soft-delete, complete, and reopen tasks.
- [x] Support Pending, In Progress, and Completed statuses.
- [x] Support Low, Medium, High, and Critical priority.
- [x] Support optional due date, life area, and goal link.

## Goals

- [x] Create, edit, complete/reopen, and soft-delete goals.
- [x] Link multiple tasks to a goal.
- [x] Calculate progress from active linked tasks.
- [x] Display linked-task count and progress.

## Habits

- [x] Create, edit, track, and soft-delete daily habits.
- [x] Prevent duplicate completion for one habit/date.
- [x] Toggle today's completion.
- [x] Calculate current streak.
- [x] Display seven-day completion history and consistency.

## Daily Planner

- [x] Rank candidates deterministically from priority, due date, goal importance, and inactivity.
- [x] Generate up to three Top Priorities.
- [x] Generate up to two Recommended Tasks.
- [x] Generate up to two Suggested Habits.
- [x] Validate AI source IDs against supplied candidates.
- [x] Persist one stable plan per local date.

## Weekly Review

- [x] Display completed-task count.
- [x] Display current goal progress summary.
- [x] Display habit consistency.
- [x] Count missed overdue tasks and missed habit activities.
- [x] Generate simple observations and recommendations.
- [x] Persist and reload the latest review.

## Life Balance

- [x] Score Career, Health, Learning, and Personal Development.
- [x] Combine task completion, goal progress, and habit consistency.
- [x] Exclude areas with no data rather than treating them as zero.
- [x] Display area scores and an overall score.

## UX and engineering

- [x] Dashboard, Brain Dump, Tasks, Goals, Habits, Reports, and Settings navigation.
- [x] English and Persian RTL.
- [x] Light and dark themes.
- [x] Offline-first SQLite persistence.
- [x] Replaceable AI provider and mobile privacy consent.
- [x] Unit tests and CI definition.
- [ ] Device-level accessibility and visual-polish QA.
- [ ] Android, Windows, and iOS release signing.
- [ ] Production-provider prompt evaluation and cost testing.
- [ ] Production API authentication and HTTPS deployment.
