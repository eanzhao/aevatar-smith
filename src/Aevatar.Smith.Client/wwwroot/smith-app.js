// Aevatar Smith Frontend Application
class SmithApp {
    constructor() {
        this.currentSection = 'home';
        this.toolGAgents = [];
        this.aiGAgents = [];
        this.eventTypes = [];
        this.debugSession = null;
        this.chatSession = null;
        this.signalRConnection = null;
        
        this.initializeApp();
    }

    async initializeApp() {
        this.setupNavigation();
        this.setupSignalR();
        await this.loadInitialData();
        console.log('Smith App initialized successfully');
    }

    setupNavigation() {
        // Handle navigation clicks
        document.querySelectorAll('.nav-link').forEach(link => {
            link.addEventListener('click', (e) => {
                e.preventDefault();
                const sectionId = link.getAttribute('href').substring(1);
                this.navigateToSection(sectionId);
            });
        });

        // Setup enter key for message input
        document.getElementById('message-input').addEventListener('keypress', (e) => {
            if (e.key === 'Enter') {
                this.sendMessage();
            }
        });
        
        // Setup debug section event listeners
        this.setupDebugEventListeners();
    }
    
    setupDebugEventListeners() {
        // GAgent selection change
        document.getElementById('debug-gagent-select').addEventListener('change', async () => {
            await this.onGAgentSelected();
        });
        
        // Event type selection change
        document.getElementById('event-type-select').addEventListener('change', () => {
            this.onEventTypeSelected();
        });
    }

    navigateToSection(sectionId) {
        // Update navigation
        document.querySelectorAll('.nav-link').forEach(link => {
            link.classList.remove('active');
        });
        document.querySelector(`#nav-${sectionId}`).classList.add('active');

        // Update content
        document.querySelectorAll('.section').forEach(section => {
            section.style.display = 'none';
        });
        document.getElementById(`section-${sectionId}`).style.display = 'block';

        this.currentSection = sectionId;

        // Load section-specific data
        this.loadSectionData(sectionId);
    }

    async loadSectionData(sectionId) {
        switch (sectionId) {
            case 'discovery':
                await this.loadGAgentDiscovery();
                break;
            case 'debug':
                await this.loadToolGAgents();
                // Don't load event types initially - they will be loaded when a GAgent is selected
                this.initEventTypeSelect();
                break;
            case 'chat':
                await this.loadAIGAgents();
                break;
            case 'sessions':
                await this.loadActiveSessions();
                break;
            case 'stats':
                await this.loadStatistics();
                break;
        }
    }

    async setupSignalR() {
        this.signalRConnection = new signalR.HubConnectionBuilder()
            .withUrl("/smithHub")
            .build();

        // Handle debug events
        this.signalRConnection.on("DebugEvent", (debugEvent) => {
            this.handleDebugEvent(debugEvent);
        });

        // Handle chat chunks
        this.signalRConnection.on("ChatChunk", (chunk) => {
            this.handleChatChunk(chunk);
        });

        // Handle chat responses
        this.signalRConnection.on("ChatResponse", (response) => {
            this.handleChatResponse(response);
        });

        try {
            await this.signalRConnection.start();
            console.log("SignalR Connected.");
        } catch (err) {
            console.error("SignalR Connection Error: ", err);
            this.showNotification("SignalR connection failed", "error");
        }
    }

    async loadInitialData() {
        try {
            await Promise.all([
                this.loadGAgentDiscovery(),
                this.loadEventTypes(),
                this.loadStatistics()
            ]);
        } catch (error) {
            console.error('Error loading initial data:', error);
            this.showNotification('Failed to load initial data', 'error');
        }
    }

    async loadGAgentDiscovery() {
        try {
            const [toolGAgentsResponse, aiGAgentsResponse] = await Promise.all([
                fetch('/api/gagentdiscovery/tool'),
                fetch('/api/gagentdiscovery/chatai')
            ]);

            this.toolGAgents = await toolGAgentsResponse.json();
            this.aiGAgents = await aiGAgentsResponse.json();

            this.renderGAgentLists();
        } catch (error) {
            console.error('Error loading GAgent discovery:', error);
            this.showNotification('Failed to load GAgents', 'error');
        }
    }

    renderGAgentLists() {
        // Render Tool GAgents
        const toolContainer = document.getElementById('tool-gagents');
        const toolCountBadge = document.getElementById('tool-count');
        
        toolCountBadge.textContent = this.toolGAgents.length;
        
        if (this.toolGAgents.length === 0) {
            toolContainer.innerHTML = '<p class="text-muted">No Tool GAgents found</p>';
        } else {
            toolContainer.innerHTML = this.toolGAgents.map(gagent => this.renderGAgentCard(gagent)).join('');
        }

        // Render AI GAgents  
        const aiContainer = document.getElementById('ai-gagents');
        const aiCountBadge = document.getElementById('ai-count');
        
        aiCountBadge.textContent = this.aiGAgents.length;
        
        if (this.aiGAgents.length === 0) {
            aiContainer.innerHTML = '<p class="text-muted">No AI GAgents found</p>';
        } else {
            aiContainer.innerHTML = this.aiGAgents.map(gagent => this.renderGAgentCard(gagent)).join('');
        }

        // Update select dropdowns
        this.updateGAgentSelects();
    }

    renderGAgentCard(gagent) {
        const statusClass = gagent.isAvailable ? 'success' : 'secondary';
        const statusText = gagent.isAvailable ? 'Available' : 'Unavailable';
        
        return `
            <div class="card gagent-card mb-2" data-gagent="${gagent.typeName}">
                <div class="card-body p-3">
                    <div class="d-flex justify-content-between align-items-center">
                        <div>
                            <h6 class="card-title mb-1">${gagent.displayName}</h6>
                            <small class="text-muted">${gagent.description || 'No description'}</small>
                        </div>
                        <span class="status-badge bg-${statusClass} text-white">${statusText}</span>
                    </div>
                    <div class="mt-2">
                        <small class="text-muted">
                            <i class="fas fa-cube me-1"></i>${gagent.baseType}
                            <i class="fas fa-box ms-2 me-1"></i>${gagent.assemblyName}
                        </small>
                    </div>
                </div>
            </div>
        `;
    }

    updateGAgentSelects() {
        // Update debug select
        const debugSelect = document.getElementById('debug-gagent-select');
        debugSelect.innerHTML = '<option value="">Select a Tool GAgent...</option>';
        this.toolGAgents.forEach(gagent => {
            if (gagent.isAvailable) {
                debugSelect.innerHTML += `<option value="${gagent.typeName}">${gagent.displayName}</option>`;
            }
        });

        // Update chat select
        const chatSelect = document.getElementById('chat-gagent-select');
        chatSelect.innerHTML = '<option value="">Select an AI GAgent...</option>';
        this.aiGAgents.forEach(gagent => {
            if (gagent.isAvailable) {
                chatSelect.innerHTML += `<option value="${gagent.typeName}">${gagent.displayName}</option>`;
            }
        });
    }

    async loadToolGAgents() {
        // Already loaded in discovery, just update the select
        this.updateGAgentSelects();
    }

    async loadAIGAgents() {
        // Already loaded in discovery, just update the select
        this.updateGAgentSelects();
    }

    async loadEventTypes() {
        try {
            const response = await fetch('/api/gagentdiscovery/events');
            this.eventTypes = await response.json();
            this.updateEventTypeSelect();
        } catch (error) {
            console.error('Error loading event types:', error);
            this.showNotification('Failed to load event types', 'error');
        }
    }

    initEventTypeSelect() {
        const eventSelect = document.getElementById('event-type-select');
        eventSelect.innerHTML = '<option value="">Select a Tool GAgent first...</option>';
        eventSelect.disabled = true;
    }
    
    updateEventTypeSelect() {
        const eventSelect = document.getElementById('event-type-select');
        eventSelect.innerHTML = '<option value="">Select an event type...</option>';
        
        if (!this.eventTypes || this.eventTypes.length === 0) {
            const option = document.createElement('option');
            option.disabled = true;
            option.textContent = 'No event types available for this GAgent';
            eventSelect.appendChild(option);
            eventSelect.disabled = true;
            return;
        }
        
        eventSelect.disabled = false;
        
        // Group events by namespace for better organization
        const groupedEvents = this.eventTypes.reduce((groups, event) => {
            const namespace = event.namespace || 'Other';
            if (!groups[namespace]) {
                groups[namespace] = [];
            }
            groups[namespace].push(event);
            return groups;
        }, {});

        Object.keys(groupedEvents).sort().forEach(namespace => {
            const optgroup = document.createElement('optgroup');
            optgroup.label = namespace;
            
            groupedEvents[namespace].forEach(event => {
                const option = document.createElement('option');
                option.value = event.typeName;
                option.textContent = `${event.displayName} (${event.typeName.split('.').pop()})`;
                option.setAttribute('data-template', event.jsonTemplate);
                optgroup.appendChild(option);
            });
            
            eventSelect.appendChild(optgroup);
        });
    }
    
    async onGAgentSelected() {
        const selectedGAgent = document.getElementById('debug-gagent-select').value;
        if (!selectedGAgent) {
            this.initEventTypeSelect();
            return;
        }
        
        // Load event types for the selected GAgent
        await this.loadEventTypesForGAgent(selectedGAgent);
        this.updateDebugUI();
    }
    
    async loadEventTypesForGAgent(gagentTypeName) {
        try {
            const response = await fetch(`/api/gagentdiscovery/${encodeURIComponent(gagentTypeName)}/events`);
            this.eventTypes = await response.json();
            
            console.log(`Loaded ${this.eventTypes.length} event types for GAgent ${gagentTypeName}`);
                
            this.updateEventTypeSelect();
        } catch (error) {
            console.error('Error loading event types for GAgent:', error);
            this.eventTypes = [];
            this.updateEventTypeSelect();
            this.showNotification('Failed to load event types for selected GAgent', 'warning');
        }
    }

    async startDebugSession() {
        const selectedGAgent = document.getElementById('debug-gagent-select').value;
        if (!selectedGAgent) {
            this.showNotification('Please select a GAgent', 'warning');
            return;
        }

        try {
            const response = await fetch('/api/debug/sessions', {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json'
                },
                body: JSON.stringify({
                    gAgentTypeName: selectedGAgent,
                    configuration: {
                        verboseLogging: true,
                        captureStateSnapshots: true,
                        traceEventExecution: true
                    }
                })
            });

            if (response.ok) {
                this.debugSession = await response.json();
                
                // Join SignalR group
                await this.signalRConnection.invoke("JoinDebugSession", this.debugSession.sessionId);
                
                // Load event types for this GAgent
                await this.loadEventTypesForGAgent(selectedGAgent);
                
                this.updateDebugUI();
                this.showNotification('Debug session started', 'success');
            } else {
                const error = await response.json();
                this.showNotification(error.error || 'Failed to start debug session', 'error');
            }
        } catch (error) {
            console.error('Error starting debug session:', error);
            this.showNotification('Failed to start debug session', 'error');
        }
    }

    async stopDebugSession() {
        if (!this.debugSession) return;

        try {
            const response = await fetch(`/api/debug/sessions/${this.debugSession.sessionId}`, {
                method: 'DELETE'
            });

            if (response.ok) {
                // Leave SignalR group
                await this.signalRConnection.invoke("LeaveDebugSession", this.debugSession.sessionId);
                
                this.debugSession = null;
                this.updateDebugUI();
                this.showNotification('Debug session stopped', 'info');
            }
        } catch (error) {
            console.error('Error stopping debug session:', error);
            this.showNotification('Failed to stop debug session', 'error');
        }
    }

    updateDebugUI() {
        const controls = document.getElementById('debug-session-controls');
        const active = document.getElementById('debug-session-active');
        const executeBtn = document.getElementById('execute-btn');
        const eventTypeSelect = document.getElementById('event-type-select');
        const eventData = document.getElementById('event-data');

        if (this.debugSession) {
            controls.style.display = 'none';
            active.style.display = 'block';
            executeBtn.disabled = false;
            eventTypeSelect.disabled = false;
            document.getElementById('debug-active-gagent').textContent = this.debugSession.gAgentTypeName;
        } else {
            controls.style.display = 'block';
            active.style.display = 'none';
            executeBtn.disabled = true;
            eventTypeSelect.disabled = true;
            eventData.value = '';
            this.eventTypes = [];
            this.updateEventTypeSelect();
            document.getElementById('execution-results').innerHTML = 
                '<p class="text-muted text-center">Start a debug session and execute events to see results here.</p>';
        }
    }

    async executeEvent() {
        if (!this.debugSession) {
            this.showNotification('No active debug session', 'warning');
            return;
        }

        const eventDataText = document.getElementById('event-data').value.trim();
        if (!eventDataText) {
            this.showNotification('Please enter event data', 'warning');
            return;
        }

        try {
            const eventData = JSON.parse(eventDataText);
            
            const response = await fetch(`/api/debug/sessions/${this.debugSession.sessionId}/execute`, {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json'
                },
                body: JSON.stringify({
                    sessionId: this.debugSession.sessionId,
                    event: eventData,
                    waitForResults: true
                })
            });

            if (response.ok) {
                const result = await response.json();
                this.displayExecutionResult(result);
            } else {
                const error = await response.json();
                this.showNotification(error.error || 'Failed to execute event', 'error');
            }
        } catch (error) {
            console.error('Error executing event:', error);
            this.showNotification('Invalid event JSON or execution failed', 'error');
        }
    }

    displayExecutionResult(result) {
        const resultsContainer = document.getElementById('execution-results');
        
        const resultHtml = `
            <div class="execution-item">
                <div class="d-flex justify-content-between align-items-center mb-2">
                    <strong>Execution ${result.executionId}</strong>
                    <span class="status-badge bg-${result.isSuccess ? 'success' : 'danger'} text-white">
                        ${result.isSuccess ? 'Success' : 'Failed'}
                    </span>
                </div>
                <div class="mb-2">
                    <small><i class="fas fa-clock me-1"></i>Duration: ${result.duration}</small>
                </div>
                ${result.errorMessage ? `<div class="alert alert-danger p-2">${result.errorMessage}</div>` : ''}
                ${result.resultEvents.length > 0 ? `
                    <div class="mt-2">
                        <small><strong>Result Events (${result.resultEvents.length}):</strong></small>
                        <pre class="mt-1"><code>${JSON.stringify(result.resultEvents, null, 2)}</code></pre>
                    </div>
                ` : ''}
            </div>
        `;
        
        resultsContainer.innerHTML = resultHtml + resultsContainer.innerHTML;
    }

    async startChatSession() {
        const selectedGAgent = document.getElementById('chat-gagent-select').value;
        if (!selectedGAgent) {
            this.showNotification('Please select an AI GAgent', 'warning');
            return;
        }

        const systemPrompt = document.getElementById('system-prompt').value.trim();

        try {
            const response = await fetch('/api/chat/sessions', {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json'
                },
                body: JSON.stringify({
                    gAgentTypeName: selectedGAgent,
                    systemPrompt: systemPrompt || null,
                    configuration: {
                        maxHistoryLength: 50,
                        enableStreaming: true
                    }
                })
            });

            if (response.ok) {
                this.chatSession = await response.json();
                
                // Join SignalR group
                await this.signalRConnection.invoke("JoinChatSession", this.chatSession.sessionId);
                
                this.updateChatUI();
                this.clearChatMessages();
                this.showNotification('Chat session started', 'success');
            } else {
                const error = await response.json();
                this.showNotification(error.error || 'Failed to start chat session', 'error');
            }
        } catch (error) {
            console.error('Error starting chat session:', error);
            this.showNotification('Failed to start chat session', 'error');
        }
    }

    async stopChatSession() {
        if (!this.chatSession) return;

        try {
            const response = await fetch(`/api/chat/sessions/${this.chatSession.sessionId}`, {
                method: 'DELETE'
            });

            if (response.ok) {
                // Leave SignalR group
                await this.signalRConnection.invoke("LeaveChatSession", this.chatSession.sessionId);
                
                this.chatSession = null;
                this.updateChatUI();
                this.clearChatMessages();
                this.showNotification('Chat session stopped', 'info');
            }
        } catch (error) {
            console.error('Error stopping chat session:', error);
            this.showNotification('Failed to stop chat session', 'error');
        }
    }

    updateChatUI() {
        const sessionInfo = document.getElementById('chat-session-info');
        const messageInput = document.getElementById('message-input');
        const sendBtn = document.getElementById('send-btn');

        if (this.chatSession) {
            sessionInfo.style.display = 'block';
            messageInput.disabled = false;
            sendBtn.disabled = false;
            document.getElementById('chat-active-gagent').textContent = this.chatSession.gAgentTypeName;
        } else {
            sessionInfo.style.display = 'none';
            messageInput.disabled = true;
            sendBtn.disabled = true;
        }
    }

    async sendMessage() {
        if (!this.chatSession) {
            this.showNotification('No active chat session', 'warning');
            return;
        }

        const messageInput = document.getElementById('message-input');
        const message = messageInput.value.trim();
        
        if (!message) {
            this.showNotification('Please enter a message', 'warning');
            return;
        }

        // Add user message to chat
        this.addChatMessage('user', message);
        messageInput.value = '';

        // Add typing indicator
        this.addTypingIndicator();

        try {
            // Use SignalR for real-time streaming
            await this.signalRConnection.invoke("SendChatMessage", {
                sessionId: this.chatSession.sessionId,
                message: message,
                enableStreaming: true
            });
        } catch (error) {
            console.error('Error sending message:', error);
            this.removeTypingIndicator();
            this.showNotification('Failed to send message', 'error');
        }
    }

    addChatMessage(role, content) {
        const messagesContainer = document.getElementById('chat-messages');
        
        const messageDiv = document.createElement('div');
        messageDiv.className = `message ${role}`;
        
        const contentDiv = document.createElement('div');
        contentDiv.className = 'message-content';
        contentDiv.textContent = content;
        
        messageDiv.appendChild(contentDiv);
        messagesContainer.appendChild(messageDiv);
        
        // Scroll to bottom
        messagesContainer.scrollTop = messagesContainer.scrollHeight;
    }

    addTypingIndicator() {
        const messagesContainer = document.getElementById('chat-messages');
        
        const typingDiv = document.createElement('div');
        typingDiv.className = 'message assistant';
        typingDiv.id = 'typing-indicator';
        
        const contentDiv = document.createElement('div');
        contentDiv.className = 'message-content';
        contentDiv.innerHTML = '<div class="loading-spinner"></div> AI is thinking...';
        
        typingDiv.appendChild(contentDiv);
        messagesContainer.appendChild(typingDiv);
        
        messagesContainer.scrollTop = messagesContainer.scrollHeight;
    }

    removeTypingIndicator() {
        const typingIndicator = document.getElementById('typing-indicator');
        if (typingIndicator) {
            typingIndicator.remove();
        }
    }

    clearChatMessages() {
        const messagesContainer = document.getElementById('chat-messages');
        messagesContainer.innerHTML = this.chatSession ? 
            '' : '<div class="text-center text-muted">Start a chat session to begin conversation</div>';
    }

    async clearChatHistory() {
        if (!this.chatSession) return;

        try {
            const response = await fetch(`/api/chat/sessions/${this.chatSession.sessionId}/history`, {
                method: 'DELETE'
            });

            if (response.ok) {
                this.clearChatMessages();
                this.showNotification('Chat history cleared', 'info');
            }
        } catch (error) {
            console.error('Error clearing chat history:', error);
            this.showNotification('Failed to clear chat history', 'error');
        }
    }

    handleDebugEvent(debugEvent) {
        console.log('Debug event received:', debugEvent);
        
        if (debugEvent.eventType === 'EventExecuted') {
            try {
                const result = JSON.parse(debugEvent.data);
                this.displayExecutionResult(result);
            } catch (error) {
                console.error('Error parsing debug event data:', error);
            }
        }
    }

    handleChatChunk(chunk) {
        this.removeTypingIndicator();
        
        // Find or create the assistant message for streaming
        let assistantMessage = document.querySelector('.message.assistant.streaming');
        if (!assistantMessage) {
            assistantMessage = document.createElement('div');
            assistantMessage.className = 'message assistant streaming';
            
            const contentDiv = document.createElement('div');
            contentDiv.className = 'message-content';
            contentDiv.textContent = '';
            
            assistantMessage.appendChild(contentDiv);
            document.getElementById('chat-messages').appendChild(assistantMessage);
        }
        
        const contentDiv = assistantMessage.querySelector('.message-content');
        contentDiv.textContent += chunk.content;
        
        // Scroll to bottom
        const messagesContainer = document.getElementById('chat-messages');
        messagesContainer.scrollTop = messagesContainer.scrollHeight;
        
        if (chunk.isComplete) {
            assistantMessage.classList.remove('streaming');
        }
    }

    handleChatResponse(response) {
        this.removeTypingIndicator();
        
        if (!response.isStreaming) {
            // Non-streaming response
            this.addChatMessage('assistant', response.content);
        }
    }

    async loadActiveSessions() {
        try {
            const [debugResponse, chatResponse] = await Promise.all([
                fetch('/api/debug/sessions'),
                fetch('/api/chat/sessions')
            ]);

            const debugSessions = await debugResponse.json();
            const chatSessions = await chatResponse.json();

            this.renderActiveSessions(debugSessions, chatSessions);
        } catch (error) {
            console.error('Error loading active sessions:', error);
            this.showNotification('Failed to load active sessions', 'error');
        }
    }

    renderActiveSessions(debugSessions, chatSessions) {
        const debugList = document.getElementById('debug-sessions-list');
        const chatList = document.getElementById('chat-sessions-list');

        // Render debug sessions
        if (debugSessions.length === 0) {
            debugList.innerHTML = '<p class="text-muted">No active debug sessions</p>';
        } else {
            debugList.innerHTML = debugSessions.map(session => `
                <div class="card mb-2">
                    <div class="card-body p-3">
                        <h6>${session.gAgentTypeName}</h6>
                        <small class="text-muted">
                            Started: ${new Date(session.createdAt).toLocaleString()}<br>
                            Events: ${session.executedEventCount}
                        </small>
                    </div>
                </div>
            `).join('');
        }

        // Render chat sessions
        if (chatSessions.length === 0) {
            chatList.innerHTML = '<p class="text-muted">No active chat sessions</p>';
        } else {
            chatList.innerHTML = chatSessions.map(session => `
                <div class="card mb-2">
                    <div class="card-body p-3">
                        <h6>${session.gAgentTypeName}</h6>
                        <small class="text-muted">
                            Started: ${new Date(session.createdAt).toLocaleString()}<br>
                            Messages: ${session.messageCount}
                        </small>
                    </div>
                </div>
            `).join('');
        }
    }

    async loadStatistics() {
        try {
            const [gagentStatsResponse, debugStatsResponse, chatStatsResponse] = await Promise.all([
                fetch('/api/gagentdiscovery/stats'),
                fetch('/api/debug/stats'),
                fetch('/api/chat/stats')
            ]);

            const gagentStats = await gagentStatsResponse.json();
            const debugStats = await debugStatsResponse.json();
            const chatStats = await chatStatsResponse.json();

            this.renderStatistics(gagentStats, debugStats, chatStats);
        } catch (error) {
            console.error('Error loading statistics:', error);
            this.showNotification('Failed to load statistics', 'error');
        }
    }

    renderStatistics(gagentStats, debugStats, chatStats) {
        document.getElementById('stats-total-gagents').textContent = gagentStats.total || 0;
        document.getElementById('stats-debug-sessions').textContent = debugStats.activeSessions || 0;
        document.getElementById('stats-chat-sessions').textContent = chatStats.activeSessions || 0;
    }

    onEventTypeChanged() {
        const eventSelect = document.getElementById('event-type-select');
        const eventData = document.getElementById('event-data');
        
        if (eventSelect.value) {
            // Get the template from the selected option
            const selectedOption = eventSelect.selectedOptions[0];
            const template = selectedOption.getAttribute('data-template');
            
            if (template) {
                try {
                    // Pretty format the JSON
                    const parsedTemplate = JSON.parse(template);
                    eventData.value = JSON.stringify(parsedTemplate, null, 2);
                    
                    // Show success message
                    this.showNotification(
                        `Template loaded for ${selectedOption.textContent}`,
                        'success'
                    );
                } catch (error) {
                    eventData.value = template;
                    this.showNotification('Template loaded (manual formatting needed)', 'info');
                }
            }
        } else {
            eventData.value = '';
            eventData.placeholder = 'Select an event type above to auto-generate template...';
        }
    }

    clearEventData() {
        document.getElementById('event-data').value = '';
        document.getElementById('event-type-select').value = '';
        this.showNotification('Event data cleared', 'info');
    }

    formatEventJson() {
        const eventData = document.getElementById('event-data');
        const jsonText = eventData.value.trim();
        
        if (!jsonText) {
            this.showNotification('No JSON to format', 'warning');
            return;
        }
        
        try {
            const parsed = JSON.parse(jsonText);
            eventData.value = JSON.stringify(parsed, null, 2);
            this.showNotification('JSON formatted successfully', 'success');
        } catch (error) {
            this.showNotification('Invalid JSON format', 'error');
        }
    }

    async refreshDiscovery() {
        try {
            const response = await fetch('/api/gagentdiscovery/refresh', {
                method: 'POST'
            });

            if (response.ok) {
                await this.loadGAgentDiscovery();
                this.showNotification('Discovery refreshed', 'success');
            }
        } catch (error) {
            console.error('Error refreshing discovery:', error);
            this.showNotification('Failed to refresh discovery', 'error');
        }
    }

    showNotification(message, type = 'info') {
        // Create notification element
        const notification = document.createElement('div');
        notification.className = `alert alert-${type} alert-dismissible fade show position-fixed`;
        notification.style.cssText = 'top: 20px; right: 20px; z-index: 1050; min-width: 300px;';
        
        notification.innerHTML = `
            ${message}
            <button type="button" class="btn-close" data-bs-dismiss="alert"></button>
        `;
        
        document.body.appendChild(notification);

        // Auto-remove after 5 seconds
        setTimeout(() => {
            if (notification.parentNode) {
                notification.remove();
            }
        }, 5000);
    }
}

// Global functions for HTML onclick handlers
let smithApp;

window.addEventListener('DOMContentLoaded', () => {
    smithApp = new SmithApp();
    
    // Expose functions to global scope
    window.refreshDiscovery = () => smithApp.refreshDiscovery();
    window.startDebugSession = () => smithApp.startDebugSession();
    window.stopDebugSession = () => smithApp.stopDebugSession();
    window.executeEvent = () => smithApp.executeEvent();
    window.startChatSession = () => smithApp.startChatSession();
    window.stopChatSession = () => smithApp.stopChatSession();
    window.sendMessage = () => smithApp.sendMessage();
    window.clearChatHistory = () => smithApp.clearChatHistory();
    window.showStats = () => smithApp.navigateToSection('stats');
    window.onEventTypeChanged = () => smithApp.onEventTypeChanged();
    window.clearEventData = () => smithApp.clearEventData();
    window.formatEventJson = () => smithApp.formatEventJson();
});