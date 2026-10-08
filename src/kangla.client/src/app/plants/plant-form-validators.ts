import { ValidatorFn, Validators } from '@angular/forms';

// The API binds both care values to integers; min/max alone also accept decimals and NaN.
const wholeNumber: ValidatorFn = control => {
  if (control.value === null || control.value === undefined || control.value === '') {
    return null; // Validators.required handles empty values.
  }
  return Number.isInteger(control.value) ? null : { wholeNumber: true };
};

// Keep these aligned with PlantCreateRequestDto and PlantUpdateRequestDto.
export const plantFormValidators = {
  name: [Validators.required, Validators.pattern(/\S/), Validators.maxLength(50)],
  scientificName: [Validators.maxLength(100)],
  description: [Validators.maxLength(500)],
  location: [Validators.maxLength(100)],
  notes: [Validators.maxLength(500)],
  wateringInterval: [Validators.required, wholeNumber, Validators.min(1), Validators.max(365)],
  desiredSoilMoisturePercentage: [Validators.required, wholeNumber, Validators.min(0), Validators.max(100)],
  wateringInstructions: [Validators.maxLength(500)]
};
