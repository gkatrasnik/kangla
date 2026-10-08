import { Component, Inject } from '@angular/core';
import { MatDialogModule, MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatButtonModule } from '@angular/material/button';
import { ReactiveFormsModule, FormBuilder, FormGroup } from '@angular/forms';
import { plantFormValidators } from '../../plant-form-validators';
import { ImagesService } from '../../../shared/services/images.service';
import { PlantRecognizeResponseDto } from '../../dto/plant-recognize-response-dto';
import { ImageSrcDirective } from '../../../core/directives/imagesrc.directive';

@Component({
  selector: 'app-add-device-dialog',
  standalone: true,
  imports: [   
    MatDialogModule,  
    MatFormFieldModule, 
    ReactiveFormsModule, 
    MatInputModule, 
    MatButtonModule,
    ImageSrcDirective
  ],
  templateUrl: './add-plant-dialog.component.html',
  styleUrl: './add-plant-dialog.component.scss'
})
export class AddPlantDialogComponent {
  plantForm: FormGroup;
  selectedFile: File | null = null;
  imageId: string | null = null;
  imageUrl: string | undefined;
  isRecognizedPlant = false;
  
  constructor(
    private formBuilder: FormBuilder, 
    private dialogRef: MatDialogRef<AddPlantDialogComponent>,
    private imagesService: ImagesService,
    @Inject(MAT_DIALOG_DATA) public data: PlantRecognizeResponseDto
  ) {
    this.isRecognizedPlant = !!data?.commonName;
    this.plantForm = this.formBuilder.group({
      name: [data?.commonName || '', plantFormValidators.name],
      scientificName: [data?.latinName || '', plantFormValidators.scientificName],
      description: [data?.description || '', plantFormValidators.description],
      location: ['', plantFormValidators.location],
      notes: [data?.additionalTips || '', plantFormValidators.notes],
      wateringInterval: [data?.wateringInterval || '', plantFormValidators.wateringInterval],
      desiredSoilMoisturePercentage: [data?.desiredSoilMoisturePercentage ?? '', plantFormValidators.desiredSoilMoisturePercentage],
      wateringInstructions: [data?.wateringInstructions || '', plantFormValidators.wateringInstructions],
      imageId: [data?.imageId || null]
    });

    this.imageId = data?.imageId?.toString() || null;
    this.imageUrl = this.imagesService.getImageUrl(data?.imageId);
  }

  async onSubmit(): Promise<void> {
    if (this.plantForm.valid) {
      // Extract form values
      const formValues = this.plantForm.value;
  
      // Construct the DTO as an object
      const plantCreateDto = {
        name: formValues.name,
        scientificName: formValues.scientificName || '',
        description: formValues.description || '',
        location: formValues.location || '',
        notes: formValues.notes || '',
        wateringInterval: formValues.wateringInterval,
        desiredSoilMoisturePercentage: formValues.desiredSoilMoisturePercentage,
        wateringInstructions: formValues.wateringInstructions || '',
        imageId: this.imageId ? this.imageId : null // Ensure imageId is numeric if present
      };
  
      // Close the dialog and pass the DTO back
      this.dialogRef.close(plantCreateDto);
    }
  }

  onCancel(): void {
    if (this.imageId) {
      //Image was saved when plant was recognized. If we dont want to add a plant, we want to delete the image
      this.imagesService.deleteImage(this.imageId).subscribe(() => {
        this.dialogRef.close();
      });
    } else {
      this.dialogRef.close();
    }        
  }  
}
