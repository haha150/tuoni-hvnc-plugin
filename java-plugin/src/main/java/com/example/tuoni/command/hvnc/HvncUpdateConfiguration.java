package com.example.tuoni.command.hvnc;

import com.shelldot.tuoni.plugin.sdk.common.configuration.Configuration;
import com.shelldot.tuoni.plugin.sdk.common.configuration.JsonConfiguration;
import com.shelldot.tuoni.plugin.sdk.common.configuration.MultipartConfiguration;
import com.shelldot.tuoni.plugin.sdk.common.exceptions.SerializationException;
import com.shelldot.tuoni.plugin.sdk.common.exceptions.ValidationException;
import com.shelldot.tuoni.plugin.sdk.common.validation.ValidationViolation;
import java.nio.ByteBuffer;
import java.nio.charset.StandardCharsets;
import java.util.List;
import java.util.Set;

/**
 * Parses and validates HVNC command updates (mouse, keyboard, launch).
 *
 * <p>The update is a JSON object with a "type" field that selects the payload kind.
 * The validated JSON is re-encoded as UTF-8 for the native update callback.</p>
 */
public final class HvncUpdateConfiguration {

  private static final Set<String> MOUSE_BUTTONS = Set.of("left", "right", "middle");
  private static final Set<String> MOUSE_ACTIONS = Set.of("click", "move", "dblclick", "drag", "scroll", "down", "up");
  private static final Set<String> KEY_ACTIONS = Set.of("press", "down", "up");

  private final String jsonText;

  private HvncUpdateConfiguration(String jsonText) {
    this.jsonText = jsonText;
  }

  private static ValidationException invalid(String field, String message) {
    return new ValidationException("Invalid update", List.of(
        new ValidationViolation(field, message, ValidationViolation.ViolationType.ERROR)));
  }

  /**
   * Parse and validate an update Configuration from the operator.
   */
  static HvncUpdateConfiguration fromConfiguration(Configuration raw)
      throws ValidationException {
    JsonConfiguration json;
    if (raw instanceof JsonConfiguration value) {
      json = value;
    } else if (raw instanceof MultipartConfiguration multipart) {
      json = multipart.jsonConfiguration();
    } else {
      throw invalid("configuration", "Expected JSON update configuration");
    }
    String text = json == null ? null : json.toJSON();
    if (text == null || text.isBlank()) {
      throw invalid("configuration", "Update configuration must not be empty");
    }
    text = text.strip();

    String type = extractString(text, "type");
    if (type == null) {
      throw invalid("type", "Update must have a \"type\" field (mouse, key, or launch)");
    }

    switch (type) {
      case "mouse" -> validateMouse(text);
      case "key" -> validateKey(text);
      case "launch" -> validateLaunch(text);
      default -> throw invalid("type",
          "Unknown update type: " + type + ". Expected mouse, key, or launch");
    }

    // The JSON is validated; pass it through to native as-is.
    return new HvncUpdateConfiguration(text);
  }

  private static void validateMouse(String text) throws ValidationException {
    // x and y are required integers.
    if (extractInteger(text, "x") == null) {
      throw invalid("x", "Mouse update requires integer \"x\" coordinate");
    }
    if (extractInteger(text, "y") == null) {
      throw invalid("y", "Mouse update requires integer \"y\" coordinate");
    }
    // button is optional, default "left".
    String button = extractString(text, "button");
    if (button != null && !MOUSE_BUTTONS.contains(button)) {
      throw invalid("button", "Mouse button must be one of: left, right, middle");
    }
    // action is optional, default "click".
    String action = extractString(text, "action");
    if (action != null && !MOUSE_ACTIONS.contains(action)) {
      throw invalid("action", "Mouse action must be one of: click, move, dblclick, drag, scroll, down, up");
    }
    // scroll_delta, sx, sy are optional integers — no strict validation needed.
  }

  private static void validateKey(String text) throws ValidationException {
    // At least one of vk_code or char must be provided.
    Integer vkCode = extractInteger(text, "vk_code");
    String ch = extractString(text, "char");
    if ((vkCode == null || vkCode == 0) && (ch == null || ch.isEmpty())) {
      throw invalid("vk_code",
          "Key update requires \"vk_code\" (integer) or \"char\" (string)");
    }
    String action = extractString(text, "action");
    if (action != null && !KEY_ACTIONS.contains(action)) {
      throw invalid("action", "Key action must be one of: press, down, up");
    }
  }

  private static void validateLaunch(String text) throws ValidationException {
    String cmd = extractString(text, "cmd");
    if (cmd == null || cmd.isEmpty()) {
      throw invalid("cmd", "Launch update requires a non-empty \"cmd\" string");
    }
    if (cmd.length() > 32767) {
      throw invalid("cmd", "Command line exceeds maximum length");
    }
  }

  /**
   * Encode the validated update as a UTF-8 ByteBuffer for the native callback.
   */
  ByteBuffer toPayload() throws SerializationException {
    byte[] bytes = jsonText.getBytes(StandardCharsets.UTF_8);
    return ByteBuffer.wrap(bytes).asReadOnlyBuffer();
  }

  // --- Lightweight JSON field extractors (no library dependency) ---

  /**
   * Extract a string value for a given key from a flat JSON object.
   * Returns null if the key is not present.
   */
  private static String extractString(String json, String key) {
    String search = "\"" + key + "\"";
    int idx = json.indexOf(search);
    if (idx < 0) return null;
    int colonIdx = json.indexOf(':', idx + search.length());
    if (colonIdx < 0) return null;
    String rest = json.substring(colonIdx + 1).stripLeading();
    if (rest.isEmpty() || rest.charAt(0) != '"') return null;
    int endQuote = rest.indexOf('"', 1);
    if (endQuote < 0) return null;
    return rest.substring(1, endQuote);
  }

  /**
   * Extract an integer value for a given key from a flat JSON object.
   * Returns null if the key is not present or the value is not an integer.
   */
  private static Integer extractInteger(String json, String key) {
    String search = "\"" + key + "\"";
    int idx = json.indexOf(search);
    if (idx < 0) return null;
    int colonIdx = json.indexOf(':', idx + search.length());
    if (colonIdx < 0) return null;
    String rest = json.substring(colonIdx + 1).stripLeading();
    StringBuilder numBuf = new StringBuilder();
    for (int i = 0; i < rest.length(); i++) {
      char c = rest.charAt(i);
      if (c == '-' && numBuf.isEmpty()) {
        numBuf.append(c);
      } else if (Character.isDigit(c)) {
        numBuf.append(c);
      } else {
        break;
      }
    }
    if (numBuf.isEmpty()) return null;
    try {
      return Integer.parseInt(numBuf.toString());
    } catch (NumberFormatException e) {
      return null;
    }
  }
}
