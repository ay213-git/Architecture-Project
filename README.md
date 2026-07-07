# 🏁 Final Project — From Monolith to Production-Grade Microservices

Welcome to the **Architecture-Project** repository. This system is a highly scalable, distributed, production-ready e-commerce platform developed as the final project for the Architecture Course. 

The project demonstrates the evolution of a software system from a monolithic architecture into an asynchronous, event-driven microservices architecture.

---

## 🏗️ System Architecture Overview

The system is split into **4 core microservices**, implementing database-per-service and polyglot persistence to align with individual service data demands:

*   **OrderService:** Handles order creation and lifecycle management. Backed by a **Relational Database** (SQL Server / Oracle SQL) to ensure strict ACID transactions and financial integrity.
*   **ProductCatalogService:** Manages varying product schemas and attributes. Powered by a **Document Database** (MongoDB / NoSQL) for high-performance reads and schema flexibility, optimized with a **Redis Distributed Cache** using the cache-aside pattern.
*   **InventoryService:** Manages stock levels and item reservations during the checkout process.
*   **NotificationService:** Dispatches notifications asynchronously to customers once orders reach their final state (Confirmed/Rejected).

### Key Architectural Patterns Implemented:
1.  **API Gateway & BFF (Backend-for-Frontend):** Entry point for all external traffic via an API Gateway (YARP/Ocelot), abstracting the microservices topology and aggregating data for the web client.
2.  **Choreography-Based Saga Pattern:** Manages distributed transactions across services asynchronously using a message broker.
3.  **Load Balancing:** Redundant replicas of high-traffic services (e.g., Catalog) managed behind an Nginx load balancer.
4.  **Observability:** Distributed tracing across HTTP and Message Broker thresholds via a unified **Correlation ID**, aggregated into structured logs.

---

## 🚀 Getting Started (One-Command Startup)

The entire infrastructure, databases, broker, and microservices are containerized and can be launched locally using Docker Compose.

### Prerequisites
*   Docker Desktop installed and running.
*   .NET 8 SDK (for local development/testing).

### Spin Up the Infrastructure & Services
From the root directory of this repository, execute the following command:

```bash
docker compose up --build -d
