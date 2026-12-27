package com.example.tuoni.command.hvnc;

import com.shelldot.tuoni.plugin.sdk.common.configuration.ConfigurationSchema;
import java.util.List;

/**
 * HVNC command configuration schema.
 *
 * <p>Accepts optional "process" (string, default "explorer.exe") and
 * "tile_size" (integer 32–128, default 64). No file uploads.</p>
 */
public record HvncCommandConfigurationSchema() implements ConfigurationSchema {

  @Override
  public String jsonSchema() {
    return HvncConfiguration.JSON_SCHEMA;
  }

  @Override
  public List<FileSchema> fileSchemas() {
    return List.of();
  }
}
