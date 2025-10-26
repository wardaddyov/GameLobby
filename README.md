<!-- <img width="1278" height="555" alt="image" src="https://github.com/user-attachments/assets/abce43a5-946b-441d-9799-dded278888a6" />

<div align="center">
  <strong>A Demonstration of how Redis should be utilized in high concurrency systems</strong>
  <strong><br>This is the backend project developed with ASP.NET Core 9</strong>
</div>

## Features
### Pefromant and Reliable Under Concurrent Load

Utilizing Redis and Lua to achieve the following: 
* Fast fetching and modification of data
* Atomic opertaion suitable for high concurrency environments using Lua's single threaded execution
* Suitable for concurrent deployment on many pods

![original](https://github.com/user-attachments/assets/9373883d-fa90-4df2-b25d-7b48abe4f3f4)
 -->
<img width="1278" height="555" alt="image" src="https://github.com/user-attachments/assets/abce43a5-946b-441d-9799-dded278888a6" />

---

# 🕹️ Multiplayer Game Lobby System

A high-performance **multiplayer game lobby service** built with **ASP.NET Core** and **Redis**, designed for **clustered environments** with multiple pods.
This system ensures **atomic lobby joins**, **race condition prevention**, and **real-time scalability** across distributed nodes.

---

## 🚀 Objective

Build a **RESTful API** service that allows players to **join multiplayer lobbies** with the following key goals:

* ✅ Manage **lobbies** with a **maximum of 64 players** each.
* ✅ Handle **high concurrency** and **multiple pods** in a clustered environment.
* ✅ Notify players upon successful join.
* ✅ Use **Redis** for distributed in-memory state synchronization.
* ✅ Prevent overfilling or duplicate lobby creation once a cluster is full.
* ✅ View the number of active players by subscribing to the WebSocket connection


---

## 🧩 Features

| Feature                      | Description                                                             |
| ---------------------------- | ----------------------------------------------------------------------- |
| **Lobby Management**         | Players can join a lobby via REST API. Lobbies hold up to 64 players.   |
| **Concurrency Safety**       | Uses atomic Lua scripts in Redis to handle simultaneous join requests.  |
| **Cluster Awareness**        | Multiple pods share consistent lobby/player data through Redis.         |
| **Player Notifications**     | Players receive a message like: “You have joined the lobby with ID N”.  |
| **In-Memory System**         | Redis handles all real-time state storage (lobbies, players, counters). |
| **Real-Time Player Counter** | WebSocket integration tracks players when new joins occur.              |

---

## 🏗️ Architecture Overview

```
                        ┌──────────────────────────────┐
                        │        Player Client         │
                        │  (REST or WebSocket API)     │
                        └──────────────┬───────────────┘
                                       │
                          ┌────────────▼────────────┐
                          │      API Gateway        │
                          │   (Load Balancer / NGINX) │
                          └────────────┬────────────┘
                                       │
         ┌─────────────────────────────┼─────────────────────────────┐
         │                             │                             │
 ┌───────▼────────┐           ┌────────▼────────┐           ┌────────▼────────┐
 │   GameLobby #1 │           │   GameLobby #2 │           │   GameLobby #3 │
 │ (Pod Instance) │           │ (Pod Instance) │           │ (Pod Instance) │
 └───────┬────────┘           └────────┬────────┘           └────────┬────────┘
         │                             │                             │
         └─────────────────────────────▼─────────────────────────────┘
                                 Redis Cluster
                      (Shared in-memory data for all pods)
```

### 🧠 Redis Schema

| Key                  | Type    | Description                                 |
| -------------------- | ------- | ------------------------------------------- |
| `lobby`              | Hash    | Stores lobby details (player count, status) |
| `lobby:{id}:players` | Set     | List of player IDs in a lobby               |
| `players`            | Hash    | Player-lobby mapping                        |
| `total_players`      | String  | Tracks global player count                  |
| `next_player_id`     | String  | Auto-incrementing counter for player IDs    |

All operations that modify shared state are executed atomically via **Lua scripts**.

---

## ⚙️ Tech Stack

* **Language:** C# (.NET 9.0)
* **Framework:** ASP.NET Core Web API
* **In-Memory Store:** Redis
* **Containerization:** Docker & Docker Compose
* **WS**: WebSocket for real-time updates
* **Load Balancing:** NGINX / Kubernetes Service

---

## 🧰 Setup & Installation

### 1. Clone the repository

```bash
git clone https://github.com/wardaddyov/GameLobby.git
cd GameLobby/GameLobby
```

### 2. Run with Docker Compose

```bash
docker compose up --build
```

This will start:

* The ASP.NET Core API (listening on port `8080`)
* A Redis instance (port `6379`)

### 3. Access the API

Once containers are up, test the API:

```bash
 http://localhost:8080/swagger
```

✅ You can also test the websocket connection to get real-time player count data by opening the PlayerCount.html file in the root directory or by subscribing to the following address.

```bash
 ws://localhost:8080/ws/player-count
```
---

## 🧩 API Endpoints

| Method | Endpoint          | Description                                    |
| ------ | ----------------- | ---------------------------------------------- |
| `POST` | `/api/lobby/join` | Join a lobby (auto-assigns to existing or new) |
| `POST` | `/api/lobby/    ` | Create a new Lobby                             |
| `GET`  | `/api/lobbies`    | Get all active lobbies                         |

---

## 🧱 Design Decisions

1. **Atomicity with Redis Lua Scripts**
   To prevent race conditions when multiple players join simultaneously, Redis Lua scripts handle lobby assignment and capacity checks in one atomic operation.

2. **Pod Synchronization via Redis**
   Since each pod has its own memory space, Redis acts as the central authority to synchronize state across pods.

3. **Scalability First**
   The system is designed to scale horizontally — adding more pods won’t cause data inconsistencies.

---

The system guarantees **no overfilled lobbies** and **consistent player distribution** even under thousands of concurrent requests.

---


## 🧑‍💻 Author

**Amir Mirzababapour Sangrudi**

Software Architect

📧 [amir.sangrudi@outlook.com](mailto:amir.sangrudi@outlook.com)

---

## 🪪 License

This project is released under the **MIT License**.
Feel free to fork, modify, and use it for your own projects.
