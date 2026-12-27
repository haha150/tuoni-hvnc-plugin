#include "../common/CommunicationNamedPipes.h"

#include <exception>
#include <string>
#include <vector>

// The agent supplies FIFO paths. This library shares the agent's process.
extern "C" void run(char* pipeNameRead, char* pipeNameWrite) {
    if (!pipeNameRead || !pipeNameWrite)
        return;

    try {
        CommunicationNamedPipes client(pipeNameRead, pipeNameWrite);
        try {
            const std::vector<uint8_t> configuration = client.connect();
            // HVNC requires Windows desktop APIs and is not available on Linux.
            const std::string message = "HVNC is only available on Windows agents.";
            client.sendError(std::vector<uint8_t>(message.begin(), message.end()));
        } catch (...) { }

        client.sendReturnFailed();
    } catch (...) {
        // Contain startup/reporting exceptions across the host entrypoint.
    }
}
