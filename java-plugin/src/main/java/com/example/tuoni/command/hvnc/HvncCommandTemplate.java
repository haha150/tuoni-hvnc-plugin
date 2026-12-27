package com.example.tuoni.command.hvnc;

import com.shelldot.tuoni.plugin.sdk.command.Command;
import com.shelldot.tuoni.plugin.sdk.command.CommandContext;
import com.shelldot.tuoni.plugin.sdk.command.CommandTemplate;
import com.shelldot.tuoni.plugin.sdk.command.ExecUnitType;
import com.shelldot.tuoni.plugin.sdk.common.AgentInfo;
import com.shelldot.tuoni.plugin.sdk.common.AgentType;
import com.shelldot.tuoni.plugin.sdk.common.configuration.Configuration;
import com.shelldot.tuoni.plugin.sdk.common.configuration.ConfigurationSchema;
import com.shelldot.tuoni.plugin.sdk.common.configuration.JsonConfiguration;
import com.shelldot.tuoni.plugin.sdk.common.configuration.NamedConfiguration;
import com.shelldot.tuoni.plugin.sdk.common.exceptions.InitializationException;
import com.shelldot.tuoni.plugin.sdk.common.exceptions.ValidationException;
import java.util.List;
import java.util.Set;

public class HvncCommandTemplate implements CommandTemplate {

  static final String NAME = "hvnc";

  @Override
  public Set<ExecUnitType> getSupportedExecUnitTypes() {
    return Set.of(ExecUnitType.SHELLCODE_NATIVE, ExecUnitType.DOTNET_DLL,
        ExecUnitType.DOTNET_EXE, ExecUnitType.NATIVE_LIB);
  }

  @Override
  public String getName() {
    return NAME;
  }

  @Override
  public String getDescription() {
    return "Start a Hidden VNC session on a hidden Windows desktop with dirty-rect streaming";
  }

  @Override
  public List<NamedConfiguration> getExampleConfigurations() {
    JsonConfiguration defaultConf = () -> "{}";
    JsonConfiguration chromeConf = () -> "{\"process\":\"chrome.exe\"}";
    JsonConfiguration customTiles = () -> "{\"process\":\"explorer.exe\",\"tile_size\":48}";
    return List.of(
        new NamedConfiguration("default", defaultConf),
        new NamedConfiguration("chrome", chromeConf),
        new NamedConfiguration("custom-tiles", customTiles));
  }

  @Override
  public ConfigurationSchema getConfigurationSchema() {
    return new HvncCommandConfigurationSchema();
  }

  @Override
  public boolean canSendToAgent(AgentInfo agentInfo) {
    // HVNC is Windows-only: requires a SHELLCODE_AGENT on Windows x86 or x64.
    return agentInfo != null && agentInfo.getType() == AgentType.SHELLCODE_AGENT
        && !HvncCommand.supportedTypes(agentInfo.getLatestMetadata()).isEmpty();
  }

  @Override
  public void validateConfiguration(Configuration configuration, AgentInfo agentInfo)
      throws ValidationException {
    HvncConfiguration.fromConfiguration(configuration);
  }

  @Override
  public Command createCommand(
      int commandId,
      AgentInfo agentInfo,
      Configuration configuration,
      CommandContext commandContext)
      throws ValidationException, InitializationException {
    HvncConfiguration hvncConf = HvncConfiguration.fromConfiguration(configuration);
    return new HvncCommand(commandId, agentInfo, hvncConf, commandContext);
  }
}
