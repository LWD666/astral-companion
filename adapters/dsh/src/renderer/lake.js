// Shared by the two F294 programs. Only call for scenery, never the rig.
const FireflyLake = {
  night:[.14,.23,.39], dawn:[.73,.80,.93],
  glsl:String.raw`
    uniform vec3 lake;
    vec4 mist(vec4 c,float coverage,float tint){
      // Input, output and ONE/ONE_MINUS_SRC_ALPHA all use premultiplied RGB.
      float luma=dot(c.rgb,vec3(.213,.715,.072));
      float shade=1.-smoothstep(.28*c.a,.89*c.a+.0001,luma);
      c.rgb=mix(c.rgb,lake*c.a,shade*tint);
      return c*coverage;
    }`
};
