// Stop looking at my code, it aint pretty 😭

// Variables relating to initial point array setup; 
let cols;
let rows; 
let max_diameter;
let init_diameter; 
let x_padding; 
let y_padding;
let point_initializer;
let points = []; 

// Variables for point size; 
let size_prev = [];
let x_prev = [];
let y_prev = [];
let default_lerp_scale;
let distance_max;

// Variables for rotating mouse along the edge of the screen if it is out of bounds
let inBounds; 
let mouseXPrev;
let mouseYPrev;
let mouseXUpd;
let mouseYUpd; 


// variable for letting mouse not initialize in the upper right
let mouseMovedChecker; 

function setup() {
  let canvas = createCanvas(windowWidth, windowHeight);
  canvas.parent("p5render");
  pixelDensity(1);
  frameRate();
  point_initializer = 1;

  // THIS VALUE CAN BE MODIFIED TO CHANGE NUMBER OF POINTS
  init_diameter = 0;
  max_diameter = 41; 
  // -------------------------
  calculateDimensions();
  pointSetupInit(cols, rows); 

  default_lerp_scale = 0.04;    //Required for edge case upon resize if size is not default on frame one. 
  distance_max = 300;

  mouseXPrev = width / 2;
  mouseYPrev = height / 2;

  mouseMovedChecker = false;
  inBounds = true;

  document.addEventListener("mouseleave", () => {
    inBounds = false;
  });
  document.addEventListener("mouseenter", () => {
    inBounds = true;
  });
  document.addEventListener("visibilitychange", () => {
  if (document.hidden) {
    noLoop();   
  } else {
    loop();
  }
});

}

function draw() {
  background(35, 35, 35);
  stroke(0, 0, 0, 0);
  initializePoints();
  mouseXUpd = mouseX;
  mouseYUpd = mouseY;
  

  // I have no clue why this works when I never set mouseMovedChecker to true
  if(!mouseMovedChecker){
    if(mouseXUpd == 0 && mouseYUpd == 0) {
      mouseXUpd = width / 2;
      mouseYUpd = height / 2;
    }
  }
  if (point_initializer < points.length) {
    mouseMovedChecker = false;
    mouseXUpd = width / 2;
    mouseYUpd = height / 2;
  } else {
    if (!inBounds) {
      mouseXUpd = lerp(mouseXPrev, (width / 2) + 8 * sin(millis() / 900.0) - 4, 0.1);
      mouseYUpd = lerp(mouseYPrev, (height / 2) + 8 * sin(millis() / 1800.0) - 4, 0.1);
    }
  }

  mouseXPrev = mouseXUpd;
  mouseYPrev = mouseYUpd;


  for(let i = 0; i < point_initializer; i++) {
    let p = points[i];
    let x = x_prev[i]; 
    let y = y_prev[i]; 
    let size = size_prev[i];
    default_lerp_scale = 0.04; 
    let mouse_lerp_scale = 0.08;

    // Lerp functions for reducing snapping on window resize must go here

    let resize_lerp_scale = 0.3;
    x = lerp(x, p.x, resize_lerp_scale);
    y = lerp(y, p.y, resize_lerp_scale);
  
    // ------------------------------------------------------------------

    // Code for changing size based on proximity to mouse
 
    if(point_initializer == points.length) {                              // Optional statement - Prevents mouse position based growth before all points are displayed
      if(within_radius(x, y, mouseXUpd, mouseYUpd, distance_max)) {
        let distance_ratio = (distance(x, y, mouseXUpd, mouseYUpd) / distance_max); 
        //print(distance_ratio);
        let hover_target_size = max(init_diameter, max_diameter * (1 - distance_ratio));
        size = lerp(size_prev[i], hover_target_size, mouse_lerp_scale)
        x = lerp(x, mouseXUpd, mouse_lerp_scale * 0.1 * (1 - distance_ratio));
        y = lerp(y, mouseYUpd, 0.002);
      } else {
        size = lerp(size_prev[i], init_diameter, default_lerp_scale);
        x = lerp(x, mouseXUpd, 0.001);
        y = lerp(y, mouseYUpd, 0.001);
      }
    } else {
      size = lerp(size_prev[0], init_diameter, default_lerp_scale);
    }

    // Bandaid fix.
    if(size > max_diameter) {
      size = max_diameter;
    }

    let brightnessBalance = 0.2;
    fill(((size * 4) % (0.125 * (1050))) / brightnessBalance, ((size * 6) % (0.05 * (550))) / brightnessBalance, ((size * 9) % (0.125 * (1050))) / brightnessBalance, 300);
    size_prev[i] = size;
    x_prev[i] = x;
    y_prev[i] = y;

    square(x, y, size / 1.7) 
  }
  filter(BLUR, 2)
}


function windowResized() {
  resizeCanvas(windowWidth, windowHeight);
  calculateDimensions();
  pointSetup(cols, rows);
  initializePoints();
}


function calculateDimensions() {
  cols = floor(width / max_diameter) + 1; 
  rows = floor(height / max_diameter) + 1; 
  cols += cols % 2;
  rows += rows % 2
  x_padding = ((width - (max_diameter * cols)) * 0.5) + (max_diameter / 2); 
  y_padding = ((height - (max_diameter * rows)) * 0.5) + (max_diameter / 2); 
}

function pointSetup(cols, rows) {   // Resets size_prev to base values. Used on resize
  points = []; 
  size_prev = [];
  x_prev = [];
  y_prev = [];
  for(let i = 0; i < cols; i++) {
    for(let j = 0; j < rows; j++) {
      let x = (i * max_diameter) + x_padding;
      let y = (j * max_diameter) + y_padding;
      points.push(new pt(x, y)); 
      x_prev.push(x); 
      y_prev.push(y);
    }
  }
  for(let i = 0; i < points.length; i++) {
    let p = points[i];
    if(within_radius(p.x, p.y, mouseXUpd, mouseYUpd, distance_max)) {
      let distance_ratio = (distance(p.x, p.y, mouseXUpd, mouseYUpd) / distance_max); 
      let hover_target_size = max(init_diameter, max_diameter * (1 - distance_ratio));
      size_prev[i] = hover_target_size;
    } else {
      size_prev[i] = (init_diameter);
    }
  }
}

function pointSetupInit(cols, rows) {   // Resets size_prev to base values. Not used on resize
  points = []; 
  size_prev = [];
  x_prev = [];
  y_prev = [];
  for(let i = 0; i < cols; i++) {
    for(let j = 0; j < rows; j++) {
      let x = (i * max_diameter) + x_padding;
      let y = (j * max_diameter) + y_padding;
      points.push(new pt(x, y)); 
      x_prev.push(x); 
      y_prev.push(y);
    }
  }
  for(let i = 0; i < points.length; i++) {
      size_prev[i] = (max_diameter);
  }
}

function initializePoints() {
  if(point_initializer < points.length) {
    point_initializer += 1;;
    point_initializer = point_initializer** 1.02;
  }
  if(point_initializer > points.length) {
      point_initializer = points.length;
    } 
}

class pt {
  constructor(x, y) {
    this.x = x; 
    this.y = y; 
  }
}

function within_radius(point_x, point_y, center_x, center_y, radius) {
  return ((point_x - center_x)**2 + (point_y - center_y)**2 < (radius)**2);
}

function distance(point_x, point_y, center_x, center_y) {
  return Math.hypot((center_x - point_x), (center_y - point_y));
}