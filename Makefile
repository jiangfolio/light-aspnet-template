# 开发便利入口（生产部署请用 Dockerfile / compose.prod.yml）

.DEFAULT_GOAL := help

ROOT_DIR := $(abspath $(dir $(lastword $(MAKEFILE_LIST))))
HOST ?= 0.0.0.0
PORT ?= 5080

.PHONY: help ensure-env restore build dev test migrate up down clean

help: ## 打印开发命令
	@grep -E '^[a-zA-Z_-]+:.*?## .*$$' $(MAKEFILE_LIST) | awk 'BEGIN {FS = ":.*?## "}; {printf "\033[36m%-16s\033[0m %s\n", $$1, $$2}'

ensure-env: ## 若无 .env 则从 .env.example 复制
	@if [ ! -f "$(ROOT_DIR)/.env" ]; then \
		cp "$(ROOT_DIR)/.env.example" "$(ROOT_DIR)/.env"; \
		echo "已创建 .env（来自 .env.example）"; \
	fi

restore: ensure-env ## 还原 NuGet 依赖
	dotnet restore "$(ROOT_DIR)/Light.sln"

build: restore ## 编译解决方案
	dotnet build "$(ROOT_DIR)/Light.sln" -c Debug --no-restore

dev: ensure-env ## 开发热重载启动
	cd "$(ROOT_DIR)/src/Light.Api" && \
		ASPNETCORE_ENVIRONMENT=Development \
		ASPNETCORE_URLS=http://$(HOST):$(PORT) \
		dotnet watch run --no-launch-profile

test: ## 运行测试
	dotnet test "$(ROOT_DIR)/Light.sln" -c Debug --verbosity quiet

migrate: ensure-env ## 应用 EF 迁移到数据库
	dotnet ef database update \
		--project "$(ROOT_DIR)/src/Light.Infrastructure/Light.Infrastructure.csproj" \
		--startup-project "$(ROOT_DIR)/src/Light.Api/Light.Api.csproj"

up: ## 本地 compose 启动
	docker compose -f "$(ROOT_DIR)/compose.yml" up -d --build

down: ## 本地 compose 停止
	docker compose -f "$(ROOT_DIR)/compose.yml" down

clean: ## 清理编译产物
	dotnet clean "$(ROOT_DIR)/Light.sln"
	@find "$(ROOT_DIR)" -type d \( -name bin -o -name obj \) -prune -exec rm -rf {} + 2>/dev/null || true
	@echo "已清理"
