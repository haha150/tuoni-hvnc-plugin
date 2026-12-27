package com.example.tuoni.command.hvnc;

import com.shelldot.tuoni.plugin.sdk.common.configuration.Configuration;
import com.shelldot.tuoni.plugin.sdk.common.configuration.JsonConfiguration;
import com.shelldot.tuoni.plugin.sdk.common.configuration.MultipartConfiguration;
import com.shelldot.tuoni.plugin.sdk.common.exceptions.ValidationException;
import com.shelldot.tuoni.plugin.sdk.common.validation.ValidationViolation;
import java.nio.ByteBuffer;
import java.nio.ByteOrder;
import java.nio.charset.StandardCharsets;
import java.util.List;

/**
 * HVNC command configuration.
 *
 * <p>The command accepts an optional "process" field (the program to launch on
 * the hidden desktop, default "explorer.exe") and an optional "tile_size" field
 * (pixel size of dirty-rect tiles, default 64, range 32–128).</p>
 *
 * <p>Native payload layout (little-endian):</p>
 * <pre>
 *   uint16  tile_size
 *   uint16  process_name_bytes (UTF-8 length)
 *   byte[]  process_name (UTF-8, no terminator)
 * </pre>
 */
public record HvncConfiguration(String process, int tileSize) {

  public static final String JSON_SCHEMA = """
      {
        "$schema": "https://json-schema.org/draft/2020-12/schema",
        "$id": "tuoni-community/hvnc.schema.json",
        "title": "HVNC command configuration",
        "type": "object",
        "properties": {
          "process": {
            "description": "Process to launch on the hidden desktop (default: explorer.exe)",
            "type": "string",
            "default": "explorer.exe",
            "maxLength": 260
          },
          "tile_size": {
            "description": "Pixel size of dirty-rect tiles (default: 64)",
            "type": "integer",
            "default": 64,
            "minimum": 32,
            "maximum": 128
          }
        },
        "additionalProperties": false
      }
      """;

  static ValidationException invalid(String field, String message) {
    return new ValidationException("Invalid configuration", List.of(
        new ValidationViolation(field, message, ValidationViolation.ViolationType.ERROR)));
  }

  static HvncConfiguration fromConfiguration(Configuration raw) throws ValidationException {
    JsonConfiguration json;
    if (raw instanceof JsonConfiguration value) {
      json = value;
    } else if (raw instanceof MultipartConfiguration multipart) {
      if (!multipart.files().isEmpty()) {
        throw invalid("files", "HVNC does not accept file uploads");
      }
      json = multipart.jsonConfiguration();
    } else {
      throw invalid("configuration", "Expected JSON configuration");
    }
    String text = json == null ? null : json.toJSON();
    if (text == null) {
      // No JSON body at all — use defaults.
      return new HvncConfiguration("explorer.exe", 64);
    }

    // Lightweight JSON parsing without a library dependency. The schema is small
    // enough that manual extraction works. Accept {} and optional fields.
    text = text.strip();
    if (text.equals("{}")) {
      return new HvncConfiguration("explorer.exe", 64);
    }

    String process = "explorer.exe";
    int tileSize = 64;

    // Extract "process" field if present.
    int processIdx = text.indexOf("\"process\"");
    if (processIdx >= 0) {
      int colonIdx = text.indexOf(':', processIdx + 9);
      if (colonIdx < 0) throw invalid("process", "Malformed JSON");
      int startQuote = text.indexOf('"', colonIdx + 1);
      if (startQuote < 0) throw invalid("process", "Expected a string value");
      int endQuote = text.indexOf('"', startQuote + 1);
      if (endQuote < 0) throw invalid("process", "Unterminated string");
      process = text.substring(startQuote + 1, endQuote);
      if (process.isEmpty()) {
        throw invalid("process", "Process name must not be empty");
      }
      if (process.length() > 260) {
        throw invalid("process", "Process name exceeds 260 characters");
      }
    }

    // Extract "tile_size" field if present.
    int tileSizeIdx = text.indexOf("\"tile_size\"");
    if (tileSizeIdx >= 0) {
      int colonIdx = text.indexOf(':', tileSizeIdx + 11);
      if (colonIdx < 0) throw invalid("tile_size", "Malformed JSON");
      String rest = text.substring(colonIdx + 1).stripLeading();
      StringBuilder numBuf = new StringBuilder();
      for (int i = 0; i < rest.length(); i++) {
        char c = rest.charAt(i);
        if (Character.isDigit(c)) numBuf.append(c);
        else break;
      }
      if (numBuf.isEmpty()) throw invalid("tile_size", "Expected an integer");
      try {
        tileSize = Integer.parseInt(numBuf.toString());
      } catch (NumberFormatException e) {
        throw invalid("tile_size", "Expected an integer");
      }
      if (tileSize < 32 || tileSize > 128) {
        throw invalid("tile_size", "Must be between 32 and 128");
      }
    }

    return new HvncConfiguration(process, tileSize);
  }

  /**
   * Serialize configuration for the native exec-unit payload.
   */
  ByteBuffer toPayload() {
    byte[] processBytes = process.getBytes(StandardCharsets.UTF_8);
    ByteBuffer buf = ByteBuffer.allocate(4 + processBytes.length)
        .order(ByteOrder.LITTLE_ENDIAN);
    buf.putShort((short) tileSize);
    buf.putShort((short) processBytes.length);
    buf.put(processBytes);
    return buf.flip();
  }
}
