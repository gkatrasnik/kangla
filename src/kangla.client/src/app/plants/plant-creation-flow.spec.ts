import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { fakeAsync, TestBed, tick } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { LoadingService } from '../core/loading/loading.service';
import { NotificationService } from '../core/notifications/notification.service';
import { ImagesService } from '../shared/services/images.service';
import { AddPlantDialogComponent } from './components/add-plant-dialog/add-plant-dialog.component';
import { PlantCreationService } from './plant-creation.service';

describe('Photo recognition to plant creation', () => {
  let service: PlantCreationService;
  let http: HttpTestingController;
  let dialogs: MatDialog;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideNoopAnimations(),
        { provide: ImagesService, useValue: {
          resizeImage: (file: File) => Promise.resolve(file),
          getImageUrl: () => undefined
        } },
        { provide: LoadingService, useValue: { loadingOn: () => {}, loadingOff: () => {} } },
        { provide: NotificationService, useValue: {
          showNonErrorSnackBar: () => {},
          showClientError: jasmine.createSpy('showClientError')
        } }
      ]
    });
    service = TestBed.inject(PlantCreationService);
    http = TestBed.inject(HttpTestingController);
    dialogs = TestBed.inject(MatDialog);
  });

  afterEach(() => {
    http.verify();
    dialogs.closeAll();
  });

  function recognize(target: number | null | undefined): AddPlantDialogComponent {
    service.identify(new File(['photo'], 'plant.jpg', { type: 'image/jpeg' })).subscribe();
    tick();
    const request = http.expectOne('/api/Plants/Recognize');
    expect(request.request.method).toBe('POST');
    request.flush({
      commonName: 'Fern',
      wateringInterval: 7,
      desiredSoilMoisturePercentage: target,
      identificationConfidence: 'high',
      error: ''
    });
    tick();
    return dialogs.openDialogs[0].componentInstance as AddPlantDialogComponent;
  }

  [0, 55, 100].forEach(target => {
    it(`sends the recognized moisture target ${target} in the actual JSON request`, fakeAsync(() => {
      const form = recognize(target);
      expect(form.plantForm.valid).toBeTrue();
      form.onSubmit();
      tick();

      const request = http.expectOne('/api/Plants');
      expect(request.request.method).toBe('POST');
      const payload = JSON.parse(request.request.serializeBody() as string);
      expect(payload.desiredSoilMoisturePercentage).toBe(target);
      request.flush({ ...payload, id: 1 });
      tick();
    }));
  });

  [null, undefined].forEach(target => {
    it(`blocks submission when recognition returns ${target}, then sends the user's value`, fakeAsync(() => {
      const form = recognize(target);
      expect(form.plantForm.invalid).toBeTrue();
      form.onSubmit();
      tick();
      http.expectNone('/api/Plants');

      form.plantForm.controls['desiredSoilMoisturePercentage'].setValue(45);
      form.onSubmit();
      tick();
      const request = http.expectOne('/api/Plants');
      const payload = JSON.parse(request.request.serializeBody() as string);
      expect(payload.desiredSoilMoisturePercentage).toBe(45);
      request.flush({ ...payload, id: 1 });
      tick();
    }));
  });
});
