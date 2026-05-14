#!/bin/bash

# Container Service (cs.sh) - Docker Management Script
# Usage: ./cs.sh [up|down|details|ps]

CONFIG_FILE=".env"
SCRIPT_DIR="."

# Function to load configuration from docker-app.sh
load_config() {
    if [ ! -f "$SCRIPT_DIR/$CONFIG_FILE" ]; then
        echo "Error: Configuration file '$CONFIG_FILE' not found!"
        exit 1
    fi
    
    # Source the configuration file to load variables
    source "$SCRIPT_DIR/$CONFIG_FILE"
    
    # Export variables for docker-compose
    export app_name
    export subdomain
}

# Function to start containers
cmd_up() {
    load_config
    echo "Starting application: $app_name (subdomain: $subdomain)"
    echo "---"
    cd "$SCRIPT_DIR"
    sudo docker compose up -d
    echo "---"
    echo "Application started successfully!"
}

# Function to stop containers
cmd_down() {
    load_config
    echo "Stopping application: $app_name"
    echo "---"
    cd "$SCRIPT_DIR"
    sudo docker compose down
    echo "---"
    echo "Application stopped successfully!"
}


# Function to show logs in containers
cmd_logs() {
    load_config
    echo "Logs of application: $app_name"
    echo "---"
    sudo docker compose logs $app_name
    echo "---"
    echo "End of logging"
}

# Function to open shell in containers
cmd_shell() {
    load_config
    echo "Application: $app_name shell"
    sudo docker exec -it $app_name sh
}


# Function to show details of the application
cmd_details() {
    load_config
    echo "=== Application Details ==="
    echo "Application Name: $app_name"
    echo "Subdomain: $subdomain"
    echo ""
    
    # Get container information from docker-compose
    cd "$SCRIPT_DIR"
    CONTAINERS=$(sudo docker compose ps -q 2>/dev/null)
    
    if [ -z "$CONTAINERS" ]; then
        echo "No containers running for this application."
        exit 0
    fi
    
    for container_id in $CONTAINERS; do
        # Get container details
        CONTAINER_NAME=$(sudo docker inspect --format='{{.Name}}' $container_id | sed 's/\///')
        CONTAINER_STATUS=$(sudo docker inspect --format='{{.State.Status}}' $container_id)
        CONTAINER_IMAGE=$(sudo docker inspect --format='{{.Config.Image}}' $container_id)
        
        echo "=== Container: $CONTAINER_NAME ==="
        echo "Status: $CONTAINER_STATUS"
        echo "Image: $CONTAINER_IMAGE"
        
        # Get IP address
        CONTAINER_IP=$(sudo docker inspect --format='{{range .NetworkSettings.Networks}}{{.IPAddress}}{{end}}' $container_id)
        echo "IP Address: $CONTAINER_IP"
        
        # Get port mappings
        echo "Port Mappings:"
        sudo docker port $container_id 2>/dev/null | while read line; do
            echo "  $line"
        done
        
        # Get network information
        echo "Networks:"
        sudo docker inspect --format='{{range $key, $value := .NetworkSettings.Networks}}  {{$key}}: {{$value.IPAddress}}{{"\n"}}{{end}}' $container_id
        
        # Get environment variables
        echo "Environment Variables:"
        sudo docker inspect --format='{{range .Config.Env}}  {{.}}{{"\n"}}{{end}}' $container_id | grep -E "(APP_NAME|SUBDOMAIN)"
        
        # Get volumes
        echo "Volumes:"
        sudo docker inspect --format='{{range .Mounts}}  {{.Source}} -> {{.Destination}} ({{.Type}}){{"\n"}}{{end}}' $container_id
        
        echo ""
    done
}

# Function to show all running containers
cmd_ps() {
    echo "=== All Running Docker Containers ==="
    sudo docker ps --format "table {{.ID}}\t{{.Names}}\t{{.Image}}\t{{.Status}}\t{{.Ports}}"
}

# Main command dispatcher
case "$1" in
    up)
        cmd_up
        ;;
    down)
        cmd_down
        ;;
    details)
        cmd_details
        ;;
    logs)
        cmd_logs
        ;;
    ps)
        cmd_ps
        ;;
    shell)
        cmd_shell
        ;;
    *)
        echo "Usage: $0 {up|down|details|ps}"
        echo ""
        echo "Commands:"
        echo "  up      - Start the application (reads config from $CONFIG_FILE)"
        echo "  down    - Stop the application (reads config from $CONFIG_FILE)"
        echo "  details - Show detailed information about the running application including IP"
        echo "  ps      - Show all running Docker containers"
        echo "  logs    - Show container application logs"
        echo "  shell    - Open container application shell"
        exit 1
        ;;
esac

exit 0
