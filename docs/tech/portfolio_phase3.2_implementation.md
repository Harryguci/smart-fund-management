# Phase 3.2: Real-time Order Matching Status Tracking (BFD 3.3)

## Overview

Implement real-time order status tracking and integration with external trading venues/brokers for the TradingService.

## Business Requirements (BFD 3.3)

- Real-time tracking of order matching status across external venues
- Integration with multiple trading venues/brokers
- WebSocket/SSE for live order status updates
- Order status mapping between internal and external systems
- Mock venue for development/testing

## Technical Architecture

### Database Schema Additions

1. **Venue Connections** (`trading.venue_connections`)
   - Venue configuration (name, type, API endpoints, credentials)
   - Connection status and health monitoring
   - Rate limiting and throttling settings

2. **External Order Mappings** (`trading.external_order_mappings`)
   - Mapping between internal order IDs and external venue order IDs
   - Status synchronization tracking
   - Last update timestamps

3. **Order Status Updates** (`trading.order_status_updates`)
   - Real-time status updates from external venues
   - Historical tracking of status changes
   - Update source and timestamp

4. **Venue Adapters Configuration** (`trading.venue_adapters`)
   - Adapter-specific configuration
   - Protocol settings (FIX, REST, WebSocket)
   - Message format mappings

### API Endpoints

1. **Venue Management**
   - `GET /api/admin/trading/venues` - List configured venues
   - `POST /api/admin/trading/venues` - Add new venue
   - `GET /api/admin/trading/venues/{venueId}` - Get venue details
   - `PUT /api/admin/trading/venues/{venueId}` - Update venue
   - `DELETE /api/admin/trading/venues/{venueId}` - Remove venue
   - `POST /api/admin/trading/venues/{venueId}/test-connection` - Test connection
   - `GET /api/admin/trading/venues/{venueId}/status` - Get connection status

2. **Real-time Order Status**
   - `GET /api/trading/orders/{orderId}/external-status` - Get external status mapping
   - `POST /api/trading/orders/{orderId}/sync-external` - Manually trigger status sync
   - `GET /ws/trading/order-status` - WebSocket endpoint for live updates
   - `GET /api/trading/order-status/stream` - Server-Sent Events endpoint

3. **External Order Management**
   - `GET /api/trading/external-orders` - List external orders with filters
   - `POST /api/trading/external-orders/{externalOrderId}/sync` - Sync specific external order
   - `GET /api/trading/venues/{venueId}/orders` - List orders for specific venue

### DTO Contracts

1. **Venue Management DTOs**
   - `VenueDto`: Venue details
   - `CreateVenueRequest`: New venue configuration
   - `UpdateVenueRequest`: Venue updates
   - `VenueConnectionTestResult`: Connection test result
   - `VenueStatusDto`: Current connection status

2. **External Order DTOs**
   - `ExternalOrderMappingDto`: Internal-external order mapping
   - `ExternalOrderStatusDto`: External venue order status
   - `OrderStatusUpdateDto`: Real-time status update
   - `SyncExternalOrderRequest`: Manual sync request

3. **Real-time Communication DTOs**
   - `OrderStatusNotification`: WebSocket/SSE notification
   - `SubscribeToOrderRequest`: Subscription request
   - `UnsubscribeFromOrderRequest`: Unsubscription request

### Implementation Components

#### 1. Venue Management Service

- **IVenueManager**: Interface for venue lifecycle management
- **VenueConnectionManager**: Manages connections to external venues
- **VenueAdapterFactory**: Creates venue-specific adapters
- **VenueHealthMonitor**: Monitors venue connectivity and health

#### 2. Real-time Communication Layer

- **OrderStatusHub** (SignalR): WebSocket hub for real-time updates
- **OrderStatusStreamService**: Server-Sent Events implementation
- **OrderStatusSubscriptionManager**: Manages client subscriptions
- **OrderStatusPublisher**: Publishes status updates to connected clients

#### 3. External Venue Integration

- **IVenueAdapter**: Base interface for venue adapters
- **MockVenueAdapter**: Development/testing mock adapter
- **RestVenueAdapter**: REST API-based venue adapter
- **FixVenueAdapter**: FIX protocol adapter (future)
- **WebSocketVenueAdapter**: WebSocket-based venue adapter

#### 4. Status Synchronization

- **OrderStatusSynchronizer**: Synchronizes status between internal and external systems
- **ExternalOrderMapper**: Maps internal orders to external orders
- **StatusUpdateProcessor**: Processes incoming status updates

### Workflow Design

#### Order Submission to External Venue

1. Internal order reaches "Approved" status
2. System selects appropriate venue based on configuration
3. Order details transformed to venue-specific format
4. Order submitted to external venue via adapter
5. External order ID captured and stored in mapping table
6. Status polling/WebSocket subscription initiated

#### Real-time Status Updates

1. External venue sends status update (via polling/WebSocket)
2. Venue adapter receives and normalizes update
3. StatusUpdateProcessor validates and processes update
4. Internal order status updated if needed
5. OrderStatusPublisher notifies subscribed clients
6. Status change recorded in history

#### Client Subscription

1. Client connects to WebSocket/SSE endpoint
2. Client subscribes to specific order(s)
3. SubscriptionManager tracks client subscriptions
4. When status changes, notifications sent to subscribed clients
5. Client receives real-time updates without polling

### Database Migration Script

```sql
-- Venue connections table
CREATE TABLE trading.venue_connections (
    venue_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    venue_name VARCHAR(100) NOT NULL,
    venue_type VARCHAR(50) NOT NULL, -- 'MOCK', 'REST', 'FIX', 'WEBSOCKET'
    base_url VARCHAR(500),
    api_key VARCHAR(500),
    secret_key VARCHAR(500),
    api_version VARCHAR(50),
    is_active BOOLEAN NOT NULL DEFAULT true,
    connection_status VARCHAR(50) NOT NULL DEFAULT 'DISCONNECTED', -- 'CONNECTED', 'DISCONNECTED', 'ERROR'
    last_connected_at TIMESTAMPTZ,
    last_error_at TIMESTAMPTZ,
    last_error_message TEXT,
    rate_limit_per_minute INTEGER DEFAULT 60,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    created_by VARCHAR(100),
    updated_by VARCHAR(100)
);

-- External order mappings
CREATE TABLE trading.external_order_mappings (
    mapping_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    order_id UUID NOT NULL REFERENCES trading.orders(order_id) ON DELETE CASCADE,
    venue_id UUID NOT NULL REFERENCES trading.venue_connections(venue_id) ON DELETE CASCADE,
    external_order_id VARCHAR(200) NOT NULL,
    external_order_reference VARCHAR(200),
    status_sync_status VARCHAR(50) NOT NULL DEFAULT 'PENDING', -- 'SYNCED', 'PENDING', 'FAILED'
    last_synced_at TIMESTAMPTZ,
    last_sync_error TEXT,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    UNIQUE(venue_id, external_order_id)
);

-- Order status updates
CREATE TABLE trading.order_status_updates (
    update_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    order_id UUID NOT NULL REFERENCES trading.orders(order_id) ON DELETE CASCADE,
    external_order_id VARCHAR(200),
    venue_id UUID REFERENCES trading.venue_connections(venue_id) ON DELETE SET NULL,
    status VARCHAR(50) NOT NULL,
    external_status VARCHAR(100),
    status_reason TEXT,
    filled_quantity DECIMAL(20, 8),
    remaining_quantity DECIMAL(20, 8),
    average_price DECIMAL(20, 8),
    update_source VARCHAR(50) NOT NULL, -- 'VENUE', 'MANUAL', 'SYSTEM'
    received_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    processed_at TIMESTAMPTZ,
    processed_successfully BOOLEAN,
    error_message TEXT,
    raw_update_data JSONB
);

-- Venue adapters configuration
CREATE TABLE trading.venue_adapters (
    adapter_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    venue_id UUID NOT NULL REFERENCES trading.venue_connections(venue_id) ON DELETE CASCADE,
    adapter_type VARCHAR(50) NOT NULL,
    configuration JSONB NOT NULL DEFAULT '{}',
    is_enabled BOOLEAN NOT NULL DEFAULT true,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

-- Indexes
CREATE INDEX idx_external_order_mappings_order_id ON trading.external_order_mappings(order_id);
CREATE INDEX idx_external_order_mappings_venue_id ON trading.external_order_mappings(venue_id);
CREATE INDEX idx_external_order_mappings_external_order_id ON trading.external_order_mappings(external_order_id);
CREATE INDEX idx_order_status_updates_order_id ON trading.order_status_updates(order_id);
CREATE INDEX idx_order_status_updates_received_at ON trading.order_status_updates(received_at DESC);
CREATE INDEX idx_order_status_updates_venue_id ON trading.order_status_updates(venue_id);
```

### Implementation Plan

#### Week 1: Database & Core Infrastructure

- Create Entity Framework Core entities for new tables
- Generate and apply database migration
- Create DTOs for venue and external order management
- Implement basic repository interfaces

#### Week 2: Venue Management & Adapter Pattern

- Implement IVenueManager and VenueConnectionManager
- Create MockVenueAdapter for development/testing
- Implement venue CRUD API endpoints
- Add connection testing functionality

#### Week 3: Real-time Communication Layer

- Set up SignalR for WebSocket communication
- Implement OrderStatusHub for real-time updates
- Create Server-Sent Events endpoint as alternative
- Implement subscription management

#### Week 4: Status Synchronization & Integration

- Implement OrderStatusSynchronizer
- Create ExternalOrderMapper
- Add status update processing pipeline
- Integrate with existing order workflow

#### Week 5: Testing & Refinement

- Unit tests for all new components
- Integration tests with mock venue
- Performance testing for real-time updates
- Documentation and API testing

#### Week 6: Deployment & Monitoring

- Production deployment preparation
- Monitoring and alerting setup
- Performance optimization
- User documentation

### Dependencies

1. **SignalR Package**: Add Microsoft.AspNetCore.SignalR package
2. **System.Net.WebSockets.Client**: For WebSocket client connections
3. **RabbitMQ**: Already available for event publishing
4. **PostgreSQL**: Database for new tables

### Success Metrics

- Real-time status updates within 1 second of external venue update
- Support for at least 3 different venue types (Mock, REST, WebSocket)
- Handle 1000+ concurrent WebSocket connections
- 99.9% uptime for venue connections
- Sub-second response time for status queries

### Risk Mitigation

1. **Network Issues**: Implement retry logic and circuit breakers
2. **Venue API Changes**: Use adapter pattern for abstraction
3. **Scalability Concerns**: Horizontal scaling for WebSocket servers
4. **Data Consistency**: Idempotent status update processing
