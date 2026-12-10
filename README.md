# FleetRent — Vehicle Rental Management System

An ASP.NET Core MVC (.NET 10) web application with Entity Framework Core, Npgsql (PostgreSQL), and ASP.NET Core Identity for managing fleet vehicles, customers, bookings, rental pricing/returns, and admin activity logs.

## Features
- **Authentication & Roles:** ASP.NET Core Identity login/logout with `Admin` and `Staff` roles.
- **Fleet & Customer Management:** Add, edit, search, filter, and view details for vehicles and customers (with duplicate plate/license checks).
- **Bookings & Rental Calculator:** Create bookings with overlap checking, live pricing calculation, pickup (`Active`), and return settlement (`Completed`) including late fees, discounts, extra fees, and KHQR payment modal.
- **Activity Logs (Admin):** Tracks login success/failure, logouts, bookings, pickups, returns, and CRUD changes with filtering and search.

## Group Members
- **Phorn Sunnich** — Team Leader / Manage Whole Project
- **Rorn Saran** — Member / Frontend Developer
- **Ry Visal** — Member / Frontend Developer
- **Roeurng Sokunthearong** — Member / Backend Developer

## Database Setup (PostgreSQL)
1. Install and start **PostgreSQL**.
2. Create the database (for example, `vehicle_rental_db`):
   ```sql
   CREATE DATABASE vehicle_rental_db;
