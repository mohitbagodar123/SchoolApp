import 'package:core/core.dart';
import 'package:flutter/material.dart';
import 'package:l10n/l10n.dart';

/// Composable, bilingual (EN/HI) Flutter [FormFieldValidator] helpers.
class AppValidators {
  AppValidators._();

  /// Chains multiple validators and returns the first non-null error message.
  static FormFieldValidator<String> compose(List<FormFieldValidator<String>> validators) {
    return (value) {
      for (final validator in validators) {
        final error = validator(value);
        if (error != null) return error;
      }
      return null;
    };
  }

  static FormFieldValidator<String> required(VidyalayaLocalizations l10n) {
    return (value) => (value == null || value.trim().isEmpty) ? l10n.valRequired : null;
  }

  static FormFieldValidator<T> requiredSelection<T>(VidyalayaLocalizations l10n) {
    return (value) => value == null ? l10n.valRequired : null;
  }

  static FormFieldValidator<String> email(
    VidyalayaLocalizations l10n, {
    bool isRequired = true,
  }) {
    return (value) {
      final trimmed = value?.trim() ?? '';
      if (trimmed.isEmpty) return isRequired ? l10n.valRequired : null;
      return InputValidators.isValidEmail(trimmed) ? null : l10n.valInvalidEmail;
    };
  }

  static FormFieldValidator<String> indianMobile(
    VidyalayaLocalizations l10n, {
    bool isRequired = true,
  }) {
    return (value) {
      final trimmed = value?.trim() ?? '';
      if (trimmed.isEmpty) return isRequired ? l10n.valRequired : null;
      return InputValidators.isValidIndianMobile(trimmed) ? null : l10n.valInvalidMobile;
    };
  }

  static FormFieldValidator<String> pin6(
    VidyalayaLocalizations l10n, {
    bool isRequired = true,
  }) {
    return (value) {
      final trimmed = value?.trim() ?? '';
      if (trimmed.isEmpty) return isRequired ? l10n.valRequired : null;
      return InputValidators.isValidPin6(trimmed) ? null : l10n.valInvalidPin6;
    };
  }

  static FormFieldValidator<String> postalCode(
    VidyalayaLocalizations l10n, {
    bool isRequired = false,
  }) {
    return (value) {
      final trimmed = value?.trim() ?? '';
      if (trimmed.isEmpty) return isRequired ? l10n.valRequired : null;
      return InputValidators.isValidPinCode(trimmed) ? null : l10n.valInvalidPostalCode;
    };
  }

  static FormFieldValidator<String> aadhaar(
    VidyalayaLocalizations l10n, {
    bool isRequired = false,
  }) {
    return (value) {
      final trimmed = value?.trim() ?? '';
      if (trimmed.isEmpty) return isRequired ? l10n.valRequired : null;
      return InputValidators.isValidAadhaar(trimmed) ? null : l10n.valInvalidAadhaar;
    };
  }

  static FormFieldValidator<String> code(
    VidyalayaLocalizations l10n, {
    bool isRequired = true,
  }) {
    return (value) {
      final trimmed = value?.trim() ?? '';
      if (trimmed.isEmpty) return isRequired ? l10n.valRequired : null;
      return InputValidators.isValidCode(trimmed) ? null : l10n.valInvalidCode;
    };
  }

  static FormFieldValidator<String> ddMmYyyy(
    VidyalayaLocalizations l10n, {
    bool isRequired = true,
  }) {
    return (value) {
      final trimmed = value?.trim() ?? '';
      if (trimmed.isEmpty) return isRequired ? l10n.valRequired : null;
      return InputValidators.parseDdMmYyyy(trimmed) != null ? null : l10n.valInvalidDate;
    };
  }

  static FormFieldValidator<String> minLength(
    VidyalayaLocalizations l10n,
    int min, {
    bool isRequired = true,
  }) {
    return (value) {
      final trimmed = value?.trim() ?? '';
      if (trimmed.isEmpty) return isRequired ? l10n.valRequired : null;
      return trimmed.length >= min ? null : l10n.valMinLength(min);
    };
  }

  static FormFieldValidator<String> maxLength(VidyalayaLocalizations l10n, int max) {
    return (value) {
      final trimmed = value?.trim() ?? '';
      if (trimmed.isEmpty) return null;
      return trimmed.length <= max ? null : l10n.valMaxLength(max);
    };
  }

  static FormFieldValidator<String> positiveNumber(
    VidyalayaLocalizations l10n, {
    bool isRequired = true,
  }) {
    return (value) {
      final trimmed = value?.trim() ?? '';
      if (trimmed.isEmpty) return isRequired ? l10n.valRequired : null;
      final parsed = InputValidators.parseDoubleInRange(trimmed);
      if (parsed == null || parsed <= 0) return l10n.valPositiveNumber;
      return null;
    };
  }

  static FormFieldValidator<String> nonNegativeNumber(
    VidyalayaLocalizations l10n, {
    bool isRequired = true,
  }) {
    return (value) {
      final trimmed = value?.trim() ?? '';
      if (trimmed.isEmpty) return isRequired ? l10n.valRequired : null;
      final parsed = InputValidators.parseDoubleInRange(trimmed, min: 0);
      return parsed != null ? null : l10n.valNonNegativeNumber;
    };
  }

  static FormFieldValidator<String> numberRange(
    VidyalayaLocalizations l10n,
    double min,
    double max, {
    bool isRequired = true,
  }) {
    return (value) {
      final trimmed = value?.trim() ?? '';
      if (trimmed.isEmpty) return isRequired ? l10n.valRequired : null;
      final parsed = InputValidators.parseDoubleInRange(trimmed, min: min, max: max);
      return parsed != null ? null : l10n.valNumberRange(min, max);
    };
  }

  static FormFieldValidator<String> matchesController(
    VidyalayaLocalizations l10n,
    TextEditingController other, {
    bool isRequired = true,
  }) {
    return (value) {
      final text = value ?? '';
      if (text.trim().isEmpty) return isRequired ? l10n.valRequired : null;
      return text == other.text ? null : l10n.valPasswordsDoNotMatch;
    };
  }
}
